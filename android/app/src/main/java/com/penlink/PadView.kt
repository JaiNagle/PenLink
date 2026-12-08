package com.penlink

import android.content.Context
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.Path
import android.graphics.Rect
import android.graphics.RectF
import android.view.InputDevice
import android.view.MotionEvent
import android.view.View
import kotlin.math.atan
import kotlin.math.cos
import kotlin.math.sin
import kotlin.math.tan

/**
 * The drawing surface. Reads every S Pen sample (unbuffered, including the
 * historical samples batched into each event), turns it into a PEN message and
 * hands it to [sink]. Finger input is ignored (palm rejection).
 */
class PadView(context: Context) : View(context) {
    var sink: (ByteArray) -> Unit = {}
    var sideButtonIsEraser = false
    var showInk = true
    /** Lets a finger draw, for phones without a stylus. Fingers get a fixed pressure. */
    var allowFinger = false
    /** Called (on the UI thread) when a finger touches and finger drawing is off. */
    var onFingerIgnored: () -> Unit = {}

    /** Live values for the status line. */
    @Volatile var lastPressure = 0f; private set
    @Volatile var lastTiltDeg = 0; private set
    @Volatile var sampleCount = 0L; private set

    private var aspect = 0f
    private val area = RectF()
    private var seq = 0
    private var lastX = 0.5f
    private var lastY = 0.5f
    private var hoverX = -1f
    private var hoverY = -1f

    private val strokes = ArrayDeque<Path>()
    private var current: Path? = null

    private val areaPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        style = Paint.Style.STROKE; strokeWidth = 3f; color = Color.argb(120, 120, 170, 255)
    }
    private val fillPaint = Paint(Paint.ANTI_ALIAS_FLAG)
    private val outsidePaint = Paint().apply { color = Color.argb(255, 8, 9, 11) }
    private val inkPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        style = Paint.Style.STROKE; strokeWidth = 4f; strokeCap = Paint.Cap.ROUND
        strokeJoin = Paint.Join.ROUND; color = Color.argb(150, 220, 225, 235)
    }
    private val hoverPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        style = Paint.Style.STROKE; strokeWidth = 2f; color = Color.argb(160, 120, 170, 255)
    }

    // Android sends HOVER_EXIT right before the pen touches down. Waiting a moment
    // before telling the PC the pen left stops the PC cursor flickering on every touch.
    private val sendOutOfRange = Runnable {
        emitRaw(lastX, lastY, 0f, 0, 0, 0, 0 /* out of range */, Link.nowUs())
        hoverX = -1f
        invalidate()
    }

    private var areaFill = Color.argb(255, 17, 19, 22)

    /** Colours from the Material You scheme, so the pad matches the rest of the app. */
    fun setPalette(outside: Int, area: Int, outline: Int, ink: Int, hover: Int) {
        outsidePaint.color = outside
        areaFill = area
        areaPaint.color = outline
        inkPaint.color = ink
        hoverPaint.color = hover
        invalidate()
    }

    init {
        isFocusable = true
        isFocusableInTouchMode = true
    }

    /** Sets the PC monitor's width/height ratio; the active area is fitted to it. */
    fun setAspect(a: Float) {
        aspect = a
        updateArea()
        invalidate()
    }

    fun clearInk() {
        strokes.clear()
        current = null
        invalidate()
    }

    override fun onAttachedToWindow() {
        super.onAttachedToWindow()
        // Deliver pointer events (stylus and touch) as soon as they arrive instead of once per frame.
        requestUnbufferedDispatch(InputDevice.SOURCE_CLASS_POINTER)
    }

    override fun onSizeChanged(w: Int, h: Int, oldw: Int, oldh: Int) {
        updateArea()
        // Stop edge swipes (back gesture) from stealing strokes near the screen edges.
        systemGestureExclusionRects = listOf(Rect(0, 0, w, h))
    }

    private fun updateArea() {
        val w = width.toFloat()
        val h = height.toFloat()
        if (w <= 0 || h <= 0) return
        val margin = 16f * resources.displayMetrics.density
        val aw = w - 2 * margin
        val ah = h - 2 * margin
        if (aspect <= 0f) {
            area.set(margin, margin, w - margin, h - margin)
        } else if (aw / ah > aspect) {
            val cw = ah * aspect
            area.set((w - cw) / 2, margin, (w + cw) / 2, h - margin)
        } else {
            val ch = aw / aspect
            area.set(margin, (h - ch) / 2, w - margin, (h + ch) / 2)
        }
        sink(Protocol.encodeHello(area.width().toInt(), area.height().toInt()))
    }

    override fun onTouchEvent(e: MotionEvent): Boolean {
        val p = penIndex(e)
        if (p < 0) {
            // Finger or palm: swallow it, send nothing.
            if (e.actionMasked == MotionEvent.ACTION_DOWN) onFingerIgnored()
            return true
        }
        removeCallbacks(sendOutOfRange)

        val am = e.actionMasked
        val contact = when (am) {
            MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> false
            MotionEvent.ACTION_POINTER_UP -> e.actionIndex != p
            else -> true
        }
        val inRange = am != MotionEvent.ACTION_CANCEL
        emitAll(e, p, contact, inRange)
        if (am == MotionEvent.ACTION_UP) performClick()

        if (showInk) {
            val (x, y) = e.getX(p) to e.getY(p)
            when {
                am == MotionEvent.ACTION_DOWN -> current = Path().apply { moveTo(x, y) }.also {
                    strokes.addLast(it)
                    while (strokes.size > 60) strokes.removeFirst()
                }
                contact -> {
                    for (h in 0 until e.historySize) current?.lineTo(e.getHistoricalX(p, h), e.getHistoricalY(p, h))
                    current?.lineTo(x, y)
                }
                else -> current = null
            }
            invalidate()
        }
        return true
    }

    // The pad has no click action of its own; this keeps accessibility services informed.
    override fun performClick(): Boolean = super.performClick()

    override fun onHoverEvent(e: MotionEvent): Boolean {
        val p = penIndex(e)
        if (p < 0) return false
        when (e.actionMasked) {
            MotionEvent.ACTION_HOVER_ENTER, MotionEvent.ACTION_HOVER_MOVE -> {
                removeCallbacks(sendOutOfRange)
                emitAll(e, p, contact = false, inRange = true)
                hoverX = e.getX(p); hoverY = e.getY(p)
                invalidate()
            }
            MotionEvent.ACTION_HOVER_EXIT -> {
                postDelayed(sendOutOfRange, 60)
            }
        }
        return true
    }

    private fun penIndex(e: MotionEvent): Int {
        for (i in 0 until e.pointerCount) {
            val t = e.getToolType(i)
            if (t == MotionEvent.TOOL_TYPE_STYLUS || t == MotionEvent.TOOL_TYPE_ERASER) return i
        }
        if (allowFinger && e.pointerCount == 1 && e.getToolType(0) == MotionEvent.TOOL_TYPE_FINGER) return 0
        return -1
    }

    /** Sends the historical samples batched into [e], then the current one. */
    private fun emitAll(e: MotionEvent, p: Int, contact: Boolean, inRange: Boolean) {
        val tool = e.getToolType(p)
        val buttons = e.buttonState
        for (h in 0 until e.historySize) {
            emit(
                e.getHistoricalX(p, h), e.getHistoricalY(p, h), e.getHistoricalPressure(p, h),
                e.getHistoricalAxisValue(MotionEvent.AXIS_TILT, p, h),
                e.getHistoricalAxisValue(MotionEvent.AXIS_ORIENTATION, p, h),
                tool, buttons, contact, inRange, e.getHistoricalEventTimeNanos(h) / 1000,
            )
        }
        emit(
            e.getX(p), e.getY(p), e.getPressure(p),
            e.getAxisValue(MotionEvent.AXIS_TILT, p), e.getAxisValue(MotionEvent.AXIS_ORIENTATION, p),
            tool, buttons, contact, inRange, e.eventTimeNanos / 1000,
        )
    }

    private fun emit(
        x: Float, y: Float, pressure: Float, tilt: Float, orientation: Float,
        tool: Int, buttons: Int, contact: Boolean, inRange: Boolean, timeUs: Long,
    ) {
        val nx = ((x - area.left) / area.width()).coerceIn(0f, 1f)
        val ny = ((y - area.top) / area.height()).coerceIn(0f, 1f)

        val sideButton = buttons and MotionEvent.BUTTON_STYLUS_PRIMARY != 0
        val eraser = tool == MotionEvent.TOOL_TYPE_ERASER || (sideButtonIsEraser && sideButton)
        val barrel = sideButton && !sideButtonIsEraser

        var flags = 0
        if (contact) flags = flags or Protocol.FLAG_CONTACT
        if (inRange) flags = flags or Protocol.FLAG_RANGE
        if (barrel) flags = flags or Protocol.FLAG_BARREL
        if (eraser) flags = flags or Protocol.FLAG_ERASER

        // AXIS_TILT is the angle from vertical; AXIS_ORIENTATION is the direction the pen
        // leans (0 = toward the top of the screen, clockwise positive). Windows wants
        // the tilt split into its X and Y parts.
        val t = tan(tilt.toDouble().coerceIn(0.0, 1.55))
        val tiltX = Math.toDegrees(atan(t * sin(orientation.toDouble()))).toInt()
        val tiltY = Math.toDegrees(atan(-t * cos(orientation.toDouble()))).toInt()
        val rotation = ((Math.toDegrees(orientation.toDouble()).toInt() % 360) + 360) % 360

        // Finger "pressure" is really contact size and jumps around; use a steady medium value.
        val p = if (tool == MotionEvent.TOOL_TYPE_FINGER) 0.6f else pressure
        lastX = nx; lastY = ny
        lastPressure = if (contact) p else 0f
        lastTiltDeg = Math.toDegrees(tilt.toDouble()).toInt()
        emitRaw(nx, ny, if (contact) p.coerceIn(0f, 1f) else 0f, tiltX, tiltY, rotation, flags, timeUs)
    }

    private fun emitRaw(x: Float, y: Float, pressure: Float, tiltX: Int, tiltY: Int, rotation: Int, flags: Int, timeUs: Long) {
        sampleCount++
        sink(Protocol.encodePen(flags, seq++ and 0xFFFF, timeUs, x, y, pressure, tiltX, tiltY, rotation))
    }

    override fun onDraw(canvas: Canvas) {
        // A darker surround and a rounded "card" for the active area, so it's clear where the pad is.
        val r = 28f * resources.displayMetrics.density
        canvas.drawRect(0f, 0f, width.toFloat(), height.toFloat(), outsidePaint)
        fillPaint.color = areaFill
        canvas.drawRoundRect(area, r, r, fillPaint)
        canvas.drawRoundRect(area, r, r, areaPaint)

        if (showInk) for (s in strokes) canvas.drawPath(s, inkPaint)
        if (hoverX >= 0) canvas.drawCircle(hoverX, hoverY, 10f, hoverPaint)
    }
}
