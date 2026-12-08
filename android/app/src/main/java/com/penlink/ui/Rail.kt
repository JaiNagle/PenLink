package com.penlink.ui

import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.animateColorAsState
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.displayCutout
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.windowInsetsPadding
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Delete
import androidx.compose.material.icons.rounded.Settings
import androidx.compose.material3.ExperimentalMaterial3ExpressiveApi
import androidx.compose.material3.FilledIconButton
import androidx.compose.material3.FilledTonalIconButton
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButtonDefaults
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableDoubleStateOf
import androidx.compose.runtime.mutableFloatStateOf
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp

/** Everything the rail shows. MainActivity updates it; Compose redraws on change. */
class RailState {
    var linkName by mutableStateOf("USB")
    var linkState by mutableStateOf("Starting…")
    var connected by mutableStateOf(false)
    var rttMs by mutableDoubleStateOf(-1.0)
    var showDebug by mutableStateOf(false)
    var showClear by mutableStateOf(true)
    var samplesPerSec by mutableIntStateOf(0)
    var pressure by mutableFloatStateOf(0f)
    var tiltDeg by mutableIntStateOf(0)
}

/**
 * The narrow column beside the pad. It holds the connection status, the optional
 * debug readout and the buttons, so nothing sits on top of the drawing area.
 */
@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
fun Rail(state: RailState, onClear: () -> Unit, onSettings: () -> Unit) {
    val colors = MaterialTheme.colorScheme
    Column(
        modifier = Modifier
            .fillMaxHeight()
            .background(colors.surfaceContainerLow)
            .windowInsetsPadding(WindowInsets.displayCutout)
            .width(96.dp)
            .padding(vertical = 20.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
    ) {
        ConnectionBadge(state)

        Spacer(Modifier.weight(1f))

        AnimatedVisibility(visible = state.showDebug) {
            Column(
                horizontalAlignment = Alignment.CenterHorizontally,
                verticalArrangement = Arrangement.spacedBy(10.dp),
            ) {
                DebugValue("${state.samplesPerSec}", "samples/s")
                DebugValue("%.2f".format(state.pressure), "pressure")
                DebugValue("${state.tiltDeg}°", "tilt")
            }
        }

        Spacer(Modifier.weight(1f))

        Column(
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.spacedBy(12.dp),
        ) {
            AnimatedVisibility(visible = state.showClear) {
                FilledTonalIconButton(
                    onClick = onClear,
                    shapes = IconButtonDefaults.shapes(),
                    modifier = Modifier.size(56.dp),
                ) {
                    Icon(Icons.Rounded.Delete, contentDescription = "Clear ink on phone")
                }
            }
            FilledIconButton(
                onClick = onSettings,
                shapes = IconButtonDefaults.shapes(),
                modifier = Modifier.size(56.dp),
            ) {
                Icon(Icons.Rounded.Settings, contentDescription = "Settings")
            }
        }
    }
}

@Composable
private fun ConnectionBadge(state: RailState) {
    val colors = MaterialTheme.colorScheme
    val container by animateColorAsState(
        if (state.connected) colors.primaryContainer else colors.surfaceContainerHighest, label = "badge")
    val content = if (state.connected) colors.onPrimaryContainer else colors.onSurfaceVariant
    val dot by animateColorAsState(if (state.connected) colors.primary else colors.outline, label = "dot")

    Column(horizontalAlignment = Alignment.CenterHorizontally) {
        Surface(color = container, contentColor = content, shape = MaterialTheme.shapes.extraLarge) {
            Column(
                modifier = Modifier.padding(horizontal = 12.dp, vertical = 10.dp),
                horizontalAlignment = Alignment.CenterHorizontally,
            ) {
                Box(Modifier.size(10.dp).background(dot, CircleShape))
                Spacer(Modifier.height(6.dp))
                Text(state.linkName, style = MaterialTheme.typography.labelLarge)
            }
        }
        Spacer(Modifier.height(8.dp))
        Text(
            text = if (state.connected && state.rttMs >= 0) "%.0f ms".format(state.rttMs) else state.linkState,
            style = MaterialTheme.typography.labelSmall,
            color = colors.onSurfaceVariant,
            textAlign = TextAlign.Center,
            maxLines = 3,
            modifier = Modifier.fillMaxWidth().padding(horizontal = 8.dp),
        )
    }
}

@Composable
private fun DebugValue(value: String, label: String) {
    Column(horizontalAlignment = Alignment.CenterHorizontally) {
        Text(value, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.onSurface)
        Text(label, style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
    }
}
