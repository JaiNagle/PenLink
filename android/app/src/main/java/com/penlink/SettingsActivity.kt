package com.penlink

import android.content.Context
import android.content.Intent
import android.os.Bundle
import androidx.core.content.edit
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.ExperimentalMaterial3ExpressiveApi
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.LargeFlexibleTopAppBar
import androidx.compose.material3.ListItem
import androidx.compose.material3.ListItemDefaults
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBarDefaults
import androidx.compose.material3.rememberTopAppBarState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.input.nestedscroll.nestedScroll
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import com.penlink.ui.BodyNote
import com.penlink.ui.Card
import com.penlink.ui.Choice
import com.penlink.ui.PairingCodeField
import com.penlink.ui.PenLinkTheme
import com.penlink.ui.Section
import com.penlink.ui.SwitchRow

class Prefs(context: Context) {
    private val sp = context.getSharedPreferences("penlink", Context.MODE_PRIVATE)

    var useWifi: Boolean
        get() = sp.getBoolean("wifi", false)
        set(v) = sp.edit { putBoolean("wifi", v) }
    var wifiHost: String
        get() = sp.getString("host", "") ?: ""
        set(v) = sp.edit { putString("host", v) }
    // The PC found last time, tried directly first so reconnecting doesn't depend on broadcasts.
    var lastPcHost: String
        get() = sp.getString("lastPcHost", "") ?: ""
        set(v) = sp.edit { putString("lastPcHost", v) }
    var pairingCode: String
        get() = sp.getString("pairingCode", "") ?: ""
        set(v) = sp.edit { putString("pairingCode", v) }
    var sideButtonEraser: Boolean
        get() = sp.getBoolean("sideEraser", false)
        set(v) = sp.edit { putBoolean("sideEraser", v) }
    var leftHanded: Boolean
        get() = sp.getBoolean("leftHanded", false)
        set(v) = sp.edit { putBoolean("leftHanded", v) }
    var showInk: Boolean
        get() = sp.getBoolean("showInk", true)
        set(v) = sp.edit { putBoolean("showInk", v) }
    var showDebug: Boolean
        get() = sp.getBoolean("showDebug", false)
        set(v) = sp.edit { putBoolean("showDebug", v) }
    var allowFinger: Boolean
        get() = sp.getBoolean("allowFinger", false)
        set(v) = sp.edit { putBoolean("allowFinger", v) }
    var setupDone: Boolean
        get() = sp.getBoolean("setupDone", false)
        set(v) = sp.edit { putBoolean("setupDone", v) }
}

class SettingsActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        enableEdgeToEdge()
        super.onCreate(savedInstanceState)
        val prefs = Prefs(this)
        setContent {
            PenLinkTheme {
                SettingsScreen(
                    prefs,
                    onBack = ::finish,
                    onSetupGuide = { startActivity(Intent(this, SetupActivity::class.java)) },
                )
            }
        }
    }
}

@OptIn(ExperimentalMaterial3Api::class, ExperimentalMaterial3ExpressiveApi::class)
@Composable
private fun SettingsScreen(prefs: Prefs, onBack: () -> Unit, onSetupGuide: () -> Unit) {
    var useWifi by remember { mutableStateOf(prefs.useWifi) }
    var host by remember { mutableStateOf(prefs.wifiHost) }
    var code by remember { mutableStateOf(prefs.pairingCode) }
    var sideEraser by remember { mutableStateOf(prefs.sideButtonEraser) }
    var leftHanded by remember { mutableStateOf(prefs.leftHanded) }
    var showInk by remember { mutableStateOf(prefs.showInk) }
    var showDebug by remember { mutableStateOf(prefs.showDebug) }
    var allowFinger by remember { mutableStateOf(prefs.allowFinger) }
    var showLicences by remember { mutableStateOf(false) }

    val scroll = TopAppBarDefaults.exitUntilCollapsedScrollBehavior(rememberTopAppBarState())

    Scaffold(
        modifier = Modifier.nestedScroll(scroll.nestedScrollConnection),
        containerColor = MaterialTheme.colorScheme.surfaceContainer,
        topBar = {
            LargeFlexibleTopAppBar(
                title = { Text("Settings") },
                subtitle = { Text("PenLink") },
                navigationIcon = {
                    IconButton(onClick = onBack) {
                        Icon(Icons.AutoMirrored.Rounded.ArrowBack, contentDescription = "Back")
                    }
                },
                scrollBehavior = scroll,
                colors = TopAppBarDefaults.topAppBarColors(
                    containerColor = MaterialTheme.colorScheme.surfaceContainer,
                    scrolledContainerColor = MaterialTheme.colorScheme.surfaceContainer,
                ),
            )
        },
    ) { inner ->
        Column(
            modifier = Modifier
                .fillMaxSize()
                .verticalScroll(rememberScrollState())
                .padding(inner)
                .padding(horizontal = 16.dp)
                .padding(bottom = 24.dp),
            horizontalAlignment = Alignment.CenterHorizontally,
        ) {
            Column(Modifier.widthIn(max = 720.dp).fillMaxWidth()) {
                Section("Connection") {
                    Card(first = true, last = !useWifi) {
                        Column(Modifier.padding(16.dp)) {
                            Choice(
                                options = listOf("USB cable", "Wi-Fi"),
                                selected = if (useWifi) 1 else 0,
                                onSelect = { useWifi = it == 1; prefs.useWifi = useWifi },
                            )
                            Spacer(Modifier.height(12.dp))
                            BodyNote(
                                if (useWifi) "Wireless. The phone and PC must be on the same network."
                                else "Lowest delay. Needs USB debugging turned on; see the setup guide."
                            )
                        }
                    }
                    AnimatedVisibility(visible = useWifi) {
                        Card(last = true) {
                            Column(Modifier.padding(16.dp)) {
                                PairingCodeField(code, onChange = { code = it; prefs.pairingCode = it })
                                Spacer(Modifier.height(8.dp))
                                OutlinedTextField(
                                    value = host,
                                    onValueChange = { host = it; prefs.wifiHost = it.trim() },
                                    label = { Text("PC address (optional)") },
                                    placeholder = { Text("Found automatically") },
                                    supportingText = { Text("Only needed if your network blocks automatic discovery") },
                                    singleLine = true,
                                    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Uri),
                                    shape = MaterialTheme.shapes.large,
                                    modifier = Modifier.fillMaxWidth(),
                                )
                            }
                        }
                    }
                }

                Section("S Pen side button") {
                    Card(first = true, last = true) {
                        Column(Modifier.padding(16.dp)) {
                            Choice(
                                options = listOf("Right-click", "Eraser"),
                                selected = if (sideEraser) 1 else 0,
                                onSelect = { sideEraser = it == 1; prefs.sideButtonEraser = sideEraser },
                            )
                            Spacer(Modifier.height(12.dp))
                            BodyNote(
                                if (sideEraser) "Hold the button to erase."
                                else "Hold the button and tap for a right-click, as with a Wacom pen."
                            )
                        }
                    }
                }

                Section("Pad") {
                    SwitchRow("Left-handed", "Flips the pad so the controls sit on the right", leftHanded, first = true) {
                        leftHanded = it; prefs.leftHanded = it
                    }
                    SwitchRow("Draw with a finger", "For phones without a stylus. No pressure or hover.", allowFinger) {
                        allowFinger = it; prefs.allowFinger = it
                    }
                    SwitchRow("Show ink on the phone", "A faint copy of your strokes on the pad", showInk) {
                        showInk = it; prefs.showInk = it
                    }
                    SwitchRow("Show debug info", "Sample rate, pressure and tilt beside the pad", showDebug, last = true) {
                        showDebug = it; prefs.showDebug = it
                    }
                }

                Section("Help") {
                    LinkRow("Setup guide", "How to connect to your PC", first = true, onClick = onSetupGuide)
                    LinkRow("Licences", "PenLink is free software (GPL-3.0)", last = true) { showLicences = true }
                }

                Spacer(Modifier.height(24.dp))
                val context = LocalContext.current
                val version = remember { context.packageManager.getPackageInfo(context.packageName, 0).versionName }
                Text(
                    "PenLink $version",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                    modifier = Modifier.align(Alignment.CenterHorizontally),
                )
            }
        }
    }

    if (showLicences) {
        AlertDialog(
            onDismissRequest = { showLicences = false },
            confirmButton = { TextButton(onClick = { showLicences = false }) { Text("Close") } },
            title = { Text("Licences") },
            text = {
                Text(
                    "PenLink is free software, licensed under the GNU General Public License " +
                        "version 3 or later (www.gnu.org/licenses/gpl-3.0). It comes with no warranty.\n\n" +
                        "It uses Jetpack Compose, Material 3 and other AndroidX libraries " +
                        "© The Android Open Source Project, licensed under the Apache License 2.0 " +
                        "(www.apache.org/licenses/LICENSE-2.0)."
                )
            },
        )
    }
}

@Composable
private fun LinkRow(title: String, summary: String, first: Boolean = false, last: Boolean = false, onClick: () -> Unit) {
    Card(first, last) {
        ListItem(
            headlineContent = { Text(title) },
            supportingContent = { Text(summary) },
            colors = ListItemDefaults.colors(containerColor = MaterialTheme.colorScheme.surfaceBright),
            modifier = Modifier.clickable(onClick = onClick),
        )
    }
}
