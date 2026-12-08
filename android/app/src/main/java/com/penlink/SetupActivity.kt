package com.penlink

import android.content.Intent
import android.os.Bundle
import android.provider.Settings
import androidx.activity.ComponentActivity
import androidx.activity.OnBackPressedCallback
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.animation.AnimatedContent
import androidx.compose.foundation.Image
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawing
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.layout.windowInsetsPadding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.ExperimentalMaterial3ExpressiveApi
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.painter.Painter
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import com.penlink.ui.BodyNote
import com.penlink.ui.Card
import com.penlink.ui.Choice
import com.penlink.ui.PairingCodeField
import com.penlink.ui.PenLinkTheme

/** First-run guide; also reachable from Settings → Setup guide. */
class SetupActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        enableEdgeToEdge()
        super.onCreate(savedInstanceState)
        val prefs = Prefs(this)
        // On first run the pad can't be used until setup is finished, so Back leaves the
        // app instead of returning to the pad (which would just open setup again).
        if (!prefs.setupDone) {
            onBackPressedDispatcher.addCallback(this, object : OnBackPressedCallback(true) {
                override fun handleOnBackPressed() = finishAffinity()
            })
        }
        setContent {
            PenLinkTheme {
                SetupScreen(
                    prefs = prefs,
                    icon = painterResource(R.drawable.ic_launcher_foreground),
                    onOpenDeveloperOptions = {
                        // Opens Developer options if they're on, otherwise "About phone" where they're unlocked.
                        val dev = Intent(Settings.ACTION_APPLICATION_DEVELOPMENT_SETTINGS)
                        val about = Intent(Settings.ACTION_DEVICE_INFO_SETTINGS)
                        val devOn = Settings.Global.getInt(contentResolver, Settings.Global.DEVELOPMENT_SETTINGS_ENABLED, 0) != 0
                        runCatching { startActivity(if (devOn) dev else about) }
                    },
                    onDone = {
                        prefs.setupDone = true
                        finish()
                    },
                )
            }
        }
    }
}

@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
private fun SetupScreen(prefs: Prefs, icon: Painter, onOpenDeveloperOptions: () -> Unit, onDone: () -> Unit) {
    var useWifi by remember { mutableStateOf(prefs.useWifi) }
    var code by remember { mutableStateOf(prefs.pairingCode) }

    Surface(color = MaterialTheme.colorScheme.surfaceContainer, modifier = Modifier.fillMaxSize()) {
        Column(
            modifier = Modifier
                .fillMaxSize()
                .verticalScroll(rememberScrollState())
                .windowInsetsPadding(WindowInsets.safeDrawing)
                .padding(horizontal = 24.dp, vertical = 24.dp),
            horizontalAlignment = Alignment.CenterHorizontally,
        ) {
            Column(Modifier.widthIn(max = 640.dp).fillMaxWidth(), horizontalAlignment = Alignment.CenterHorizontally) {
                Surface(shape = CircleShape, color = MaterialTheme.colorScheme.primaryContainer, modifier = Modifier.size(96.dp)) {
                    Image(icon, contentDescription = null)
                }
                Spacer(Modifier.height(16.dp))
                Text("Welcome to PenLink", style = MaterialTheme.typography.displaySmall, textAlign = TextAlign.Center)
                Spacer(Modifier.height(8.dp))
                BodyNote(
                    "Use your phone and its stylus as a drawing tablet for your Windows PC.",
                    Modifier.padding(horizontal = 16.dp),
                )
                Spacer(Modifier.height(24.dp))

                Step(1, "Run PenLink on your PC", first = true) {
                    BodyNote("Download PenLink for Windows from the same place you got this app, and run it. It sits in the system tray.")
                }
                Step(2, "Choose how to connect") {
                    Choice(listOf("USB cable", "Wi-Fi"), if (useWifi) 1 else 0) { useWifi = it == 1 }
                }
                Step(3, if (useWifi) "Enter the pairing code" else "Turn on USB debugging", last = true) {
                    AnimatedContent(targetState = useWifi, label = "connection steps") { wifi ->
                        if (wifi) {
                            Column {
                                BodyNote("Make sure the phone and PC are on the same Wi-Fi network, then type the code shown in the PenLink window on your PC.")
                                Spacer(Modifier.height(12.dp))
                                PairingCodeField(code, onChange = { code = it })
                                Spacer(Modifier.height(8.dp))
                                BodyNote("If the phone keeps searching, a VPN on the PC or a guest network may be blocking it. USB always works.")
                            }
                        } else {
                            Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                                BodyNote("• Settings → About phone → Software information → tap Build number 7 times.")
                                BodyNote("• Settings → Developer options → turn on USB debugging.")
                                BodyNote("• Plug the phone into your PC and tap Allow when asked.")
                                Spacer(Modifier.height(6.dp))
                                OutlinedButton(onClick = onOpenDeveloperOptions) { Text("Open phone settings") }
                            }
                        }
                    }
                }

                Spacer(Modifier.height(24.dp))
                val ready = !useWifi || code.length == 6
                Button(
                    onClick = {
                        prefs.useWifi = useWifi
                        if (useWifi) prefs.pairingCode = code
                        onDone()
                    },
                    enabled = ready,
                    shapes = ButtonDefaults.shapes(),
                    modifier = Modifier.fillMaxWidth().height(56.dp),
                ) {
                    Text("Start drawing", style = MaterialTheme.typography.titleMedium)
                }
                if (!ready) {
                    Spacer(Modifier.height(8.dp))
                    BodyNote("Enter the 6-digit pairing code to continue.")
                }
            }
        }
    }
}

@Composable
private fun Step(n: Int, title: String, first: Boolean = false, last: Boolean = false, content: @Composable () -> Unit) {
    Spacer(Modifier.height(2.dp))
    Card(first, last) {
        Row(Modifier.padding(16.dp)) {
            Surface(shape = CircleShape, color = MaterialTheme.colorScheme.primary, modifier = Modifier.size(32.dp)) {
                Text(
                    "$n",
                    color = MaterialTheme.colorScheme.onPrimary,
                    style = MaterialTheme.typography.titleMedium,
                    textAlign = TextAlign.Center,
                    modifier = Modifier.padding(top = 4.dp),
                )
            }
            Spacer(Modifier.width(16.dp))
            Column(Modifier.weight(1f)) {
                Text(title, style = MaterialTheme.typography.titleMedium)
                Spacer(Modifier.height(8.dp))
                content()
            }
        }
    }
}
