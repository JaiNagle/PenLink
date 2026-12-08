package com.penlink

import java.nio.ByteBuffer
import java.nio.ByteOrder

/** Wire format shared with the Windows app. See protocol.md. */
object Protocol {
    const val PORT = 47800
    const val DISCOVERY_PORT = 47801
    const val VERSION: Byte = 2

    const val TYPE_PEN: Byte = 1
    const val TYPE_HELLO: Byte = 2
    const val TYPE_PING: Byte = 3
    const val TYPE_CONFIG: Byte = 4
    const val TYPE_PONG: Byte = 5
    const val TYPE_AUTH_FAILED: Byte = 6

    const val TAG_SIZE = 8
    const val NONCE_SIZE = 8

    const val PEN_SIZE = 32
    const val PING_SIZE = 12

    const val FLAG_CONTACT = 0x01
    const val FLAG_RANGE = 0x02
    const val FLAG_BARREL = 0x04
    const val FLAG_ERASER = 0x08

    val DISCOVERY_QUERY = "PLNK?".toByteArray(Charsets.US_ASCII)
    val DISCOVERY_REPLY = "PLNK!".toByteArray(Charsets.US_ASCII)

    private fun buf(size: Int) = ByteBuffer.allocate(size).order(ByteOrder.LITTLE_ENDIAN)

    fun encodePen(
        flags: Int, seq: Int, timestampUs: Long,
        x: Float, y: Float, pressure: Float,
        tiltX: Int, tiltY: Int, rotation: Int,
    ): ByteArray = buf(PEN_SIZE)
        .put(TYPE_PEN)
        .put(flags.toByte())
        .putShort(seq.toShort())
        .putLong(timestampUs)
        .putFloat(x)
        .putFloat(y)
        .putFloat(pressure)
        .putShort(tiltX.toShort())
        .putShort(tiltY.toShort())
        .putShort(rotation.toShort())
        .putShort(0)
        .array()

    fun encodeHello(widthPx: Int, heightPx: Int): ByteArray = buf(8)
        .put(TYPE_HELLO).put(VERSION).putShort(0)
        .putShort(widthPx.coerceIn(0, 65535).toShort())
        .putShort(heightPx.coerceIn(0, 65535).toShort())
        .array()

    fun encodePing(seq: Int, timestampUs: Long): ByteArray = buf(PING_SIZE)
        .put(TYPE_PING).put(0).putShort(seq.toShort()).putLong(timestampUs)
        .array()

    sealed interface Incoming
    data class Config(val aspect: Float) : Incoming
    data class Pong(val timestampUs: Long) : Incoming
    data object AuthFailed : Incoming

    fun parse(b: ByteArray, len: Int = b.size): Incoming? {
        if (len < 1) return null
        val bb = ByteBuffer.wrap(b, 0, len).order(ByteOrder.LITTLE_ENDIAN)
        return when (b[0]) {
            TYPE_CONFIG -> if (len >= 8) Config(bb.getFloat(4)) else null
            TYPE_PONG -> if (len >= PING_SIZE) Pong(bb.getLong(4)) else null
            TYPE_AUTH_FAILED -> AuthFailed
            else -> null
        }
    }

    /** A discovery reply: the PC's data port and the nonce for this session. */
    class Discovered(val port: Int, val nonce: ByteArray)

    fun parseDiscoveryReply(b: ByteArray, len: Int): Discovered? {
        val n = DISCOVERY_REPLY.size
        if (len < n + 2 + NONCE_SIZE) return null
        for (i in 0 until n) if (b[i] != DISCOVERY_REPLY[i]) return null
        val port = ByteBuffer.wrap(b, n, 2).order(ByteOrder.LITTLE_ENDIAN).short.toInt() and 0xFFFF
        return Discovered(port, b.copyOfRange(n + 2, n + 2 + NONCE_SIZE))
    }

    /** Key both sides derive from the 6-digit pairing code shown on the PC. */
    fun pairingKey(code: String): ByteArray =
        java.security.MessageDigest.getInstance("SHA-256").digest("PenLink pairing v1:$code".toByteArray(Charsets.UTF_8))

    /** Wi-Fi messages carry the first 8 bytes of HMAC-SHA256(key, nonce + message) on the end. */
    class Signer(key: ByteArray, private val nonce: ByteArray) {
        private val mac = javax.crypto.Mac.getInstance("HmacSHA256").apply {
            init(javax.crypto.spec.SecretKeySpec(key, "HmacSHA256"))
        }

        fun sign(msg: ByteArray): ByteArray {
            mac.update(nonce)
            mac.update(msg)
            val tag = mac.doFinal()
            return msg + tag.copyOf(TAG_SIZE)
        }
    }
}
