package com.penlink.ui

import android.content.Context
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.material3.ColorScheme
import androidx.compose.material3.ExperimentalMaterial3ExpressiveApi
import androidx.compose.material3.MaterialExpressiveTheme
import androidx.compose.material3.MotionScheme
import androidx.compose.material3.dynamicDarkColorScheme
import androidx.compose.material3.dynamicLightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.platform.LocalContext

/** Material You colours, taken from the phone's wallpaper (Android 12+, so always available here). */
fun penLinkColors(context: Context, dark: Boolean): ColorScheme =
    if (dark) dynamicDarkColorScheme(context) else dynamicLightColorScheme(context)

/**
 * Material 3 Expressive theme. The pad screen is always dark so it doesn't glare
 * beside your monitor; the settings screen follows the system theme.
 */
@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
fun PenLinkTheme(forceDark: Boolean = false, content: @Composable () -> Unit) {
    val dark = forceDark || isSystemInDarkTheme()
    MaterialExpressiveTheme(
        colorScheme = penLinkColors(LocalContext.current, dark),
        motionScheme = MotionScheme.expressive(),
        content = content,
    )
}
