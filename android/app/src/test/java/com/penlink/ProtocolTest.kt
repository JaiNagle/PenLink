package com.penlink

import org.junit.Assert.assertArrayEquals
import org.junit.Assert.assertEquals
import org.junit.Test

class ProtocolTest {
    private fun hex(s: String) = s.replace(" ", "").chunked(2).map { it.toInt(16).toByte() }.toByteArray()

    @Test
    fun penMatchesTestVector() {
        // Same vector as protocol.md and the Windows app's --selftest.
        val expected = hex(
            "01 03 02 01 40 42 0F 00 00 00 00 00 00 00 00 3F" +
            "00 00 80 3E 00 00 40 3F F6 FF 14 00 5A 00 00 00"
        )
        val actual = Protocol.encodePen(
            flags = Protocol.FLAG_CONTACT or Protocol.FLAG_RANGE, seq = 0x0102, timestampUs = 1_000_000,
            x = 0.5f, y = 0.25f, pressure = 0.75f, tiltX = -10, tiltY = 20, rotation = 90,
        )
        assertArrayEquals(expected, actual)
    }

    @Test
    fun parsesConfigAndPong() {
        assertEquals(Protocol.Config(1.5f), Protocol.parse(hex("04 00 00 00 00 00 C0 3F")))
        val pong = Protocol.encodePing(7, 123456789L).also { it[0] = Protocol.TYPE_PONG }
        assertEquals(Protocol.Pong(123456789L), Protocol.parse(pong))
    }

    @Test
    fun parsesDiscoveryReply() {
        val nonce = ByteArray(8) { it.toByte() }
        val reply = Protocol.DISCOVERY_REPLY + byteArrayOf(0xB8.toByte(), 0xBA.toByte()) + nonce
        val d = Protocol.parseDiscoveryReply(reply, reply.size)!!
        assertEquals(47800, d.port)
        assertArrayEquals(nonce, d.nonce)
        assertEquals(null, Protocol.parseDiscoveryReply(byteArrayOf(1, 2, 3), 3))
    }

    @Test
    fun signsWithPairingCode() {
        // Same vector as protocol.md and the Windows app's --selftest.
        val msg = Protocol.encodePen(
            flags = 3, seq = 0x0102, timestampUs = 1_000_000,
            x = 0.5f, y = 0.25f, pressure = 0.75f, tiltX = -10, tiltY = 20, rotation = 90,
        )
        val signed = Protocol.Signer(Protocol.pairingKey("123456"), ByteArray(8) { it.toByte() }).sign(msg)
        assertArrayEquals(msg + hex("52 84 0A AA E5 16 FE 4C"), signed)
    }
}
