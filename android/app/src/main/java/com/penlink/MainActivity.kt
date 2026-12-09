package com.penlink

import android.content.Intent
import android.content.pm.ActivityInfo
import android.content.pm.PackageManager
import android.os.Build
import android.os.Bundle
import android.view.WindowInsets
import android.view.WindowInsetsController
import android.view.WindowManager
import android.widget.LinearLayout
import android.widget.Toast
import androidx.activity.ComponentActivity
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.ui.graphics.toArgb
import androidx.compose.ui.platform.ComposeView
import com.penlink.ui.PenLinkTheme
import com.penlink.ui.Rail
import com.penlink.ui.RailState
import com.penlink.ui.penLinkColors

class MainActivity : ComponentActivity(), LinkListener {
    private lateinit var pad: PadView
    private lateinit var prefs: Prefs
    private val rail = RailState()
    private var link: Link? = null

    @Volatile private var linkText = ""
    @Volatile private var connected = false
    @Volatile private var rttMs = -1.0
    private var lastSamples = 0L
    private var lastTick = 0L

    private val ticker = object : Runnable {
        override fun run() {
            updateRail()
            pad.postDelayed(this, 250)
        }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        prefs = Prefs(this)
        window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)

        val scheme = penLinkColors(this, dark = true)
        window.decorView.setBackgroundColor(scheme.surfaceContainerLowest.toArgb())

        pad = PadView(this).apply {
            setPalette(
                outside = scheme.surfaceContainerLowest.toArgb(),
                area = scheme.surfaceContainer.toArgb(),
                outline = scheme.primary.copy(alpha = 0.55f).toArgb(),
                ink = scheme.onSurface.copy(alpha = 0.7f).toArgb(),
                hover = scheme.primary.toArgb(),
            )
        }

        val railView = ComposeView(this).apply {
            setContent {
                PenLinkTheme(forceDark = true) {
                    Rail(
                        state = rail,
                        onClear = { pad.clearInk() },
                        onSettings = { startActivity(Intent(this@MainActivity, SettingsActivity::class.java)) },
                    )
                }
            }
        }

        // The rail sits beside the pad, never over it. Left-handed mode turns the whole
        // screen 180°, which moves the rail to the other side, away from the drawing hand.
        setContentView(LinearLayout(this).apply {
            orientation = LinearLayout.HORIZONTAL
            addView(railView, LinearLayout.LayoutParams(LinearLayout.LayoutParams.WRAP_CONTENT, LinearLayout.LayoutParams.MATCH_PARENT))
            addView(pad, LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.MATCH_PARENT, 1f))
        })
    }

    private var fingerHintShown = false

    override fun onResume() {
        super.onResume()
        if (!prefs.setupDone) {
            startActivity(Intent(this, SetupActivity::class.java))
            return
        }
        requestedOrientation = if (prefs.leftHanded) ActivityInfo.SCREEN_ORIENTATION_REVERSE_LANDSCAPE
            else ActivityInfo.SCREEN_ORIENTATION_LANDSCAPE
        hideSystemBars()

        pad.sideButtonIsEraser = prefs.sideButtonEraser
        pad.showInk = prefs.showInk
        pad.allowFinger = prefs.allowFinger
        pad.onFingerIgnored = {
            if (!fingerHintShown) {
                fingerHintShown = true
                Toast.makeText(this, "Draw with the stylus. To use a finger, turn on \"Draw with a finger\" in Settings.", Toast.LENGTH_LONG).show()
            }
        }
        if (!pad.showInk) pad.clearInk()
        rail.showClear = prefs.showInk
        rail.showDebug = prefs.showDebug
        rail.linkName = if (prefs.useWifi) "Wi-Fi" else "USB"

        pad.post(ticker)
        if (prefs.useWifi && !hasLocalNetworkAccess()) {
            // The permission dialog pauses this screen; onResume runs again when it closes.
            if (!askedLocalNetwork) {
                askedLocalNetwork = true
                localNetworkRequest.launch(LOCAL_NETWORK)
            } else {
                onStatus("Allow \"Nearby devices\" for Wi-Fi", false)
            }
            return
        }

        val l = if (prefs.useWifi) WifiLink(this, prefs.wifiHost, prefs.pairingCode, prefs.lastPcHost) else UsbLink(this)
        link = l
        pad.sink = l::send
        l.start()
    }

    // Android 17 asks the user before an app may talk to other devices on the Wi-Fi network.
    private var askedLocalNetwork = false
    private val localNetworkRequest = registerForActivityResult(ActivityResultContracts.RequestPermission()) { granted ->
        if (!granted) Toast.makeText(
            this,
            "PenLink needs \"Nearby devices\" to reach your PC over Wi-Fi. Allow it in phone Settings → Apps → PenLink → Permissions, or use USB.",
            Toast.LENGTH_LONG,
        ).show()
    }

    private fun hasLocalNetworkAccess() = Build.VERSION.SDK_INT < 37 ||
        checkSelfPermission(LOCAL_NETWORK) == PackageManager.PERMISSION_GRANTED

    override fun onPause() {
        super.onPause()
        pad.removeCallbacks(ticker)
        pad.sink = {}
        link?.stop()
        link = null
        rttMs = -1.0
        connected = false
    }

    override fun onWindowFocusChanged(hasFocus: Boolean) {
        super.onWindowFocusChanged(hasFocus)
        if (hasFocus) hideSystemBars()
    }

    private fun hideSystemBars() {
        window.insetsController?.let {
            it.hide(WindowInsets.Type.systemBars())
            it.systemBarsBehavior = WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE
        }
    }

    private fun updateRail() {
        val now = System.nanoTime()
        val samples = pad.sampleCount
        rail.samplesPerSec = if (lastTick > 0) ((samples - lastSamples) * 1e9 / (now - lastTick)).toInt() else 0
        lastSamples = samples
        lastTick = now
        rail.linkState = linkText.ifEmpty { "Starting…" }
        rail.connected = connected
        rail.rttMs = rttMs
        rail.pressure = pad.lastPressure
        rail.tiltDeg = pad.lastTiltDeg
    }

    // LinkListener: called on network threads.
    override fun onStatus(text: String, connected: Boolean) {
        linkText = text
        this.connected = connected
        if (!connected) rttMs = -1.0
    }

    override fun onConfig(aspect: Float) {
        runOnUiThread { pad.setAspect(aspect) }
    }

    override fun onRtt(ms: Double) {
        rttMs = ms
    }

    override fun onPcFound(host: String) {
        if (host != prefs.lastPcHost) prefs.lastPcHost = host
    }

    private companion object {
        const val LOCAL_NETWORK = "android.permission.ACCESS_LOCAL_NETWORK"
    }
}
