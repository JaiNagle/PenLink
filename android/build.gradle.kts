plugins {
    id("com.android.application") version "9.4.1" apply false
    // Compose needs the Compose compiler plugin, which must match the Kotlin version.
    id("org.jetbrains.kotlin.plugin.compose") version "2.4.21" apply false
}
