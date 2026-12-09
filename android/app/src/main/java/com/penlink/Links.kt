package com.penlink

import android.os.SystemClock
import java.io.BufferedOutputStream
import java.io.DataInputStream
import java.net.DatagramPacket
import java.net.DatagramSocket
import java.net.InetAddress
import java.net.InetSocketAddress
import java.net.NetworkInterface
import java.net.Socket
import java.net.SocketTimeoutException
import java.util.concurrent.ArrayBlockingQueue
import java.util.concurrent.TimeUnit

/** Callbacks from a link. They arrive on background threads. */
interface LinkListener {
    fun onStatus(text: String, connected: Boolean)
    fun onConfig(aspect: Float)
    fun onRtt(ms: Double)
    /** Wi-Fi only: the PC answered from this address. */
    fun onPcFound(host: String) {}
}

/**
 * Common part of both links: a bounded queue that the UI thread fills without
 * blocking, and a sender thread that drains it and pings the PC every 500 ms.
 */
abstract class Link(protected val listener: LinkListener) {
    protected val queue = ArrayBlockingQueue<ByteArray>(2048)
    @Volatile protected var running = false
    private var thread: Thread? = null
    private var pingSeq = 0
    private var lastPing = 0L

    /** Queues a message. Never blocks; drops it if the queue is full (link stalled). */
    fun send(msg: ByteArray) {
        if (running) queue.offer(msg)
    }

    fun start() {
        if (running) return
        running = true
        thread = Thread({ run() }, "PenLink link").apply {
            priority = Thread.MAX_PRIORITY
            isDaemon = true
            start()
        }
    }

    open fun stop() {
        running = false
        thread?.interrupt()
        thread = null
    }

    protected abstract fun run()

    /** Next queued message, or a ping when it is time for one, or null after a quiet 100 ms. */
    protected fun nextOutgoing(): ByteArray? {
        val now = SystemClock.elapsedRealtime()
        if (now - lastPing >= 500) {
            lastPing = now
            return Protocol.encodePing(pingSeq++, nowUs())
        }
        return queue.poll(100, TimeUnit.MILLISECONDS)
    }

    protected fun handleIncoming(b: ByteArray, len: Int) {
        when (val m = Protocol.parse(b, len)) {
            is Protocol.Config -> listener.onConfig(m.aspect)
            is Protocol.Pong -> listener.onRtt((nowUs() - m.timestampUs) / 1000.0)
            Protocol.AuthFailed -> onAuthFailed()
            null -> {}
        }
    }

    protected open fun onAuthFailed() {}

    protected fun pause(ms: Long) {
        try { Thread.sleep(ms) } catch (_: InterruptedException) {}
    }

    companion object {
        fun nowUs(): Long = SystemClock.elapsedRealtimeNanos() / 1000
    }
}

/** USB: the PC runs `adb reverse tcp:47800 tcp:47800`, so the PC is at our own localhost. */
class UsbLink(listener: LinkListener) : Link(listener) {
    @Volatile private var socket: Socket? = null

    override fun run() {
        while (running) {
            listener.onStatus("Waiting for PC app", false)
            try {
                Socket().use { s ->
                    socket = s
                    s.tcpNoDelay = true
                    s.connect(InetSocketAddress(InetAddress.getLoopbackAddress(), Protocol.PORT), 1000)
                    queue.clear() // drop anything stale from before the connection
                    listener.onStatus("Linking…", false)
                    startReader(s)
                    val out = BufferedOutputStream(s.getOutputStream(), 8192)
                    while (running) {
                        val first = nextOutgoing() ?: continue
                        writeFrame(out, first)
                        // Send whatever else is already queued in the same write.
                        while (true) writeFrame(out, queue.poll() ?: break)
                        out.flush()
                    }
                }
            } catch (_: Exception) {
                // Not connected yet (adb reverse not set up, PC app closed) or connection lost.
            } finally {
                socket = null
            }
            if (running) pause(1000)
        }
    }

    private fun writeFrame(out: BufferedOutputStream, msg: ByteArray) {
        out.write(msg.size and 0xFF)
        out.write((msg.size shr 8) and 0xFF)
        out.write(msg)
    }

    private fun startReader(s: Socket) {
        Thread({
            try {
                val input = DataInputStream(s.getInputStream())
                val body = ByteArray(1024)
                var first = true
                while (running) {
                    val len = input.readUnsignedByte() or (input.readUnsignedByte() shl 8)
                    if (len == 0 || len > body.size) break
                    input.readFully(body, 0, len)
                    // adb accepts the connection even when the PC app isn't running, so we
                    // only count as connected once the PC app actually talks to us.
                    if (first) { first = false; listener.onStatus("Connected", true) }
                    handleIncoming(body, len)
                }
            } catch (_: Exception) {
            }
            try { s.close() } catch (_: Exception) {}
        }, "PenLink USB reader").apply { isDaemon = true; start() }
    }

    override fun stop() {
        super.stop()
        try { socket?.close() } catch (_: Exception) {}
    }
}

/**
 * Wi-Fi: UDP datagrams. Finds the PC by broadcasting on the discovery port (or by
 * asking [manualHost] directly), then signs every message with the pairing code so
 * the PC knows it really comes from this phone.
 */
class WifiLink(
    listener: LinkListener,
    private val manualHost: String,
    pairingCode: String,
    private val lastHost: String = "",
) : Link(listener) {
    private val key = Protocol.pairingKey(pairingCode.trim())
    private val hasCode = pairingCode.trim().length == 6
    @Volatile private var socket: DatagramSocket? = null
    @Volatile private var lastReply = 0L
    @Volatile private var lastAuthFailure = 0L

    override fun onAuthFailed() {
        lastAuthFailure = SystemClock.elapsedRealtime()
    }

    override fun run() {
        if (!hasCode) {
            listener.onStatus("Enter the pairing code in Settings", false)
            return
        }
        var misses = 0
        while (running) {
            try {
                DatagramSocket().use { s ->
                    socket = s
                    s.broadcast = true
                    // Keep showing "Wrong pairing code" while retrying, rather than flickering.
                    // After a few tries without an answer, say so instead of "Searching" forever.
                    if (SystemClock.elapsedRealtime() - lastAuthFailure > 10_000) listener.onStatus(when {
                        misses >= 5 && manualHost.isNotBlank() -> "No reply from ${manualHost.trim()}"
                        misses >= 5 -> "PC not found. Is PenLink open on it?"
                        manualHost.isNotBlank() -> "Connecting to ${manualHost.trim()}"
                        else -> "Searching for PC"
                    }, false)
                    val found = discover(s)
                    if (found == null) { misses++; return@use }
                    misses = 0
                    lastReply = SystemClock.elapsedRealtime()
                    queue.clear()
                    startReader(s)
                    sendLoop(s, found.first, Protocol.Signer(key, found.second))
                }
            } catch (_: Exception) {
                // Network not ready, host name not found, socket closed by stop(), ...
            } finally {
                socket = null
            }
            if (running) pause(1000)
        }
    }

    private fun discover(s: DatagramSocket): Pair<InetSocketAddress, ByteArray>? {
        // Ask one address at a time and stop at the first answer. Each query makes the PC
        // issue a new nonce (and PenLink 1.0.x PCs keep only the latest), so querying
        // several at once could leave us signing with a nonce the PC has already replaced.
        val targets = discoveryTargets()
        val wait = if (targets.size > 1) 400L else 1000L
        for (to in targets) {
            if (!running) return null
            try {
                s.send(DatagramPacket(Protocol.DISCOVERY_QUERY, Protocol.DISCOVERY_QUERY.size, to, Protocol.DISCOVERY_PORT))
            } catch (_: Exception) {
                continue // e.g. this broadcast address isn't allowed: try the next one
            }
            awaitReply(s, wait)?.let { return it }
        }
        return null
    }

    private fun awaitReply(s: DatagramSocket, waitMs: Long): Pair<InetSocketAddress, ByteArray>? {
        val buf = ByteArray(64)
        val reply = DatagramPacket(buf, buf.size)
        val deadline = SystemClock.elapsedRealtime() + waitMs
        while (running) {
            val left = deadline - SystemClock.elapsedRealtime()
            if (left <= 0) return null
            s.soTimeout = left.toInt()
            try {
                s.receive(reply)
            } catch (_: SocketTimeoutException) {
                return null
            }
            val d = Protocol.parseDiscoveryReply(buf, reply.length) ?: continue
            reply.address.hostAddress?.let { listener.onPcFound(it) }
            return InetSocketAddress(reply.address, d.port) to d.nonce
        }
        return null
    }

    /**
     * Where to ask "is a PenLink PC there?". A typed-in address is used on its own.
     * Otherwise: the PC found last time, then each network's own broadcast address
     * (e.g. 192.168.1.255), then the all-networks broadcast. Some routers drop one
     * kind of broadcast but pass the other.
     */
    private fun discoveryTargets(): List<InetAddress> {
        if (manualHost.isNotBlank()) return listOf(InetAddress.getByName(manualHost.trim()))
        val targets = LinkedHashSet<InetAddress>()
        if (lastHost.isNotBlank()) try { targets += InetAddress.getByName(lastHost) } catch (_: Exception) {}
        try {
            for (nif in NetworkInterface.getNetworkInterfaces()) {
                if (!nif.isUp || nif.isLoopback || nif.isVirtual) continue
                for (a in nif.interfaceAddresses) a.broadcast?.let { targets += it }
            }
        } catch (_: Exception) {
        }
        targets += InetAddress.getByName("255.255.255.255")
        return targets.toList()
    }

    private fun sendLoop(s: DatagramSocket, target: InetSocketAddress, signer: Protocol.Signer) {
        val pkt = DatagramPacket(ByteArray(0), 0, target)
        var shown = ""
        while (running) {
            val now = SystemClock.elapsedRealtime()
            val sinceReply = now - lastReply
            if (sinceReply > 3000) return // PC gone (or rejecting us): search again
            val wrongCode = now - lastAuthFailure < 2000
            val (text, ok) = when {
                wrongCode -> "Wrong pairing code" to false
                sinceReply < 1000 -> "Connected" to true
                else -> "No reply from PC" to false
            }
            if (text != shown) {
                shown = text
                listener.onStatus(text, ok)
            }
            val msg = nextOutgoing() ?: continue
            pkt.setData(signer.sign(msg))
            s.send(pkt)
        }
    }

    private fun startReader(s: DatagramSocket) {
        Thread({
            val buf = ByteArray(1024)
            val p = DatagramPacket(buf, buf.size)
            try {
                s.soTimeout = 0
                while (running && !s.isClosed) {
                    p.length = buf.size
                    s.receive(p)
                    if (buf[0] == Protocol.TYPE_PONG || buf[0] == Protocol.TYPE_CONFIG || buf[0] == Protocol.TYPE_AUTH_FAILED) lastReply = SystemClock.elapsedRealtime()
                    handleIncoming(buf, p.length)
                }
            } catch (_: Exception) {
            }
        }, "PenLink Wi-Fi reader").apply { isDaemon = true; start() }
    }

    override fun stop() {
        super.stop()
        socket?.close()
    }
}
