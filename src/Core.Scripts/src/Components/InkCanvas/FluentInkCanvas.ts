/**
 * Drawing surface used by FluentInkCanvas.
 * Strokes are stored as vector data and redrawn on a <canvas> element, so they can be saved, restored and erased.
 */

export namespace Microsoft.FluentUI.Blazor.Components.InkCanvas {

  const DEVICE_PEN = 1;
  const DEVICE_MOUSE = 2;
  const DEVICE_TOUCH = 4;

  interface InkPoint {
    x: number;
    y: number;
    p: number;
  }

  interface InkStroke {
    id: string;
    tool: string;
    color: string;
    width: number;
    points: InkPoint[];
  }

  interface InkOptions {
    tool: string;
    color: string;
    width: number;
    inputDevices: number;
    enabled: boolean;
  }

  let idCounter = 0;

  function newId(): string {
    idCounter++;
    return `${Date.now().toString(36)}${idCounter.toString(36)}${Math.random().toString(36).slice(2, 8)}`;
  }

  function distanceToSegment(px: number, py: number, a: InkPoint, b: InkPoint): number {
    const dx = b.x - a.x;
    const dy = b.y - a.y;
    const lengthSquared = dx * dx + dy * dy;
    let t = lengthSquared === 0 ? 0 : ((px - a.x) * dx + (py - a.y) * dy) / lengthSquared;
    t = Math.max(0, Math.min(1, t));
    return Math.hypot(px - (a.x + t * dx), py - (a.y + t * dy));
  }

  function drawStroke(ctx: CanvasRenderingContext2D, stroke: InkStroke): void {
    const points = stroke.points;
    if (points.length === 0) {
      return;
    }

    const isHighlighter = stroke.tool === 'highlighter';
    const isPencil = stroke.tool === 'pencil';
    const width = isHighlighter ? stroke.width * 3 : stroke.width;

    ctx.save();
    ctx.globalAlpha = isHighlighter ? 0.65 : isPencil ? 0.8 : 1;
    ctx.strokeStyle = stroke.color;
    ctx.fillStyle = stroke.color;
    ctx.lineJoin = 'round';
    ctx.lineCap = isHighlighter ? 'square' : 'round';

    if (points.length === 1) {
      ctx.beginPath();
      ctx.arc(points[0].x, points[0].y, width / 2, 0, Math.PI * 2);
      ctx.fill();
      ctx.restore();
      return;
    }

    const pressureVaries = stroke.tool === 'ballpoint' && points.some(point => point.p !== points[0].p);

    if (pressureVaries) {
      // Each segment is drawn with its own width, driven by the pen pressure.
      for (let i = 1; i < points.length; i++) {
        const previous = points[i - 1];
        const current = points[i];
        ctx.lineWidth = width * (0.5 + (previous.p + current.p) / 2);
        ctx.beginPath();
        ctx.moveTo(previous.x, previous.y);
        ctx.lineTo(current.x, current.y);
        ctx.stroke();
      }
    }
    else {
      ctx.lineWidth = width;
      ctx.beginPath();
      ctx.moveTo(points[0].x, points[0].y);
      // Catmull-Rom spline converted to cubic bezier segments for smooth, rounded curves.
      for (let i = 0; i < points.length - 1; i++) {
        const p0 = points[Math.max(0, i - 1)];
        const p1 = points[i];
        const p2 = points[i + 1];
        const p3 = points[Math.min(points.length - 1, i + 2)];
        ctx.bezierCurveTo(
          p1.x + (p2.x - p0.x) / 6, p1.y + (p2.y - p0.y) / 6,
          p2.x - (p3.x - p1.x) / 6, p2.y - (p3.y - p1.y) / 6,
          p2.x, p2.y);
      }
      ctx.stroke();
    }

    ctx.restore();
  }

  class InkController {
    private readonly ctx: CanvasRenderingContext2D;
    private readonly resizeObserver: ResizeObserver;
    private readonly abortController = new AbortController();
    private strokes: InkStroke[] = [];
    private current: InkStroke | null = null;
    private activePointerId: number | null = null;
    private erasing = false;
    private erasedCount = 0;

    constructor(
      private readonly canvas: HTMLCanvasElement,
      private options: InkOptions,
      private readonly component: any) {

      this.ctx = canvas.getContext('2d')!;
      canvas.style.touchAction = 'none';

      const { signal } = this.abortController;
      canvas.addEventListener('pointerdown', e => this.onPointerDown(e), { signal });
      canvas.addEventListener('pointermove', e => this.onPointerMove(e), { signal });
      canvas.addEventListener('pointerup', e => this.onPointerEnd(e), { signal });
      canvas.addEventListener('pointercancel', e => this.onPointerEnd(e), { signal });

      this.resizeObserver = new ResizeObserver(() => this.resize());
      this.resizeObserver.observe(canvas);
      this.resize();
    }

    update(options: InkOptions): void {
      this.options = options;
    }

    clear(): void {
      this.cancelCurrent();
      if (this.strokes.length > 0) {
        this.strokes = [];
        this.redraw();
        this.notify('cleared');
      }
    }

    getStrokes(): InkStroke[] {
      return this.strokes.map(stroke => ({ ...stroke, points: stroke.points.map(point => ({ ...point })) }));
    }

    setStrokes(strokes: InkStroke[] | null): void {
      this.cancelCurrent();
      this.strokes = (strokes ?? []).map(stroke => ({
        id: stroke.id || newId(),
        tool: stroke.tool,
        color: stroke.color,
        width: stroke.width,
        points: (stroke.points ?? []).map(point => ({ x: point.x, y: point.y, p: point.p ?? 0.5 })),
      }));
      this.redraw();
      this.notify('restored');
    }

    toDataUrl(type: string): string {
      return this.canvas.toDataURL(type);
    }

    dispose(): void {
      this.abortController.abort();
      this.resizeObserver.disconnect();
    }

    private resize(): void {
      const ratio = window.devicePixelRatio || 1;
      const width = Math.max(1, Math.round(this.canvas.clientWidth * ratio));
      const height = Math.max(1, Math.round(this.canvas.clientHeight * ratio));
      if (this.canvas.width !== width || this.canvas.height !== height) {
        this.canvas.width = width;
        this.canvas.height = height;
      }
      this.ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
      this.redraw();
    }

    private redraw(): void {
      this.ctx.clearRect(0, 0, this.canvas.clientWidth, this.canvas.clientHeight);
      for (const stroke of this.strokes) {
        drawStroke(this.ctx, stroke);
      }
      if (this.current) {
        drawStroke(this.ctx, this.current);
      }
    }

    private cancelCurrent(): void {
      this.current = null;
      this.erasing = false;
      this.erasedCount = 0;
      this.activePointerId = null;
    }

    private isAllowed(e: PointerEvent): boolean {
      if (!this.options.enabled) {
        return false;
      }
      switch (e.pointerType) {
        case 'pen': return (this.options.inputDevices & DEVICE_PEN) !== 0;
        case 'touch': return (this.options.inputDevices & DEVICE_TOUCH) !== 0;
        default: return (this.options.inputDevices & DEVICE_MOUSE) !== 0 && e.button === 0;
      }
    }

    private toPoint(e: PointerEvent): InkPoint {
      const rect = this.canvas.getBoundingClientRect();
      const pressure = e.pointerType === 'pen' && e.pressure > 0 ? e.pressure : 0.5;
      return { x: e.clientX - rect.left, y: e.clientY - rect.top, p: pressure };
    }

    private onPointerDown(e: PointerEvent): void {
      if (this.activePointerId !== null || !this.isAllowed(e)) {
        return;
      }

      e.preventDefault();
      this.activePointerId = e.pointerId;
      this.canvas.setPointerCapture(e.pointerId);

      const point = this.toPoint(e);
      if (this.options.tool === 'eraser') {
        this.erasing = true;
        this.erasedCount = 0;
        this.erase(point);
      }
      else {
        this.current = {
          id: newId(),
          tool: this.options.tool,
          color: this.options.color,
          width: this.options.width,
          points: [point],
        };
        this.redraw();
      }
    }

    private onPointerMove(e: PointerEvent): void {
      if (e.pointerId !== this.activePointerId) {
        return;
      }

      const events = typeof e.getCoalescedEvents === 'function' ? e.getCoalescedEvents() : [];
      const sources = events.length > 0 ? events : [e];
      for (const source of sources) {
        const point = this.toPoint(source);
        if (this.erasing) {
          this.erase(point);
        }
        else if (this.current) {
          this.current.points.push(point);
        }
      }

      if (!this.erasing) {
        this.redraw();
      }
    }

    private onPointerEnd(e: PointerEvent): void {
      if (e.pointerId !== this.activePointerId) {
        return;
      }

      if (this.canvas.hasPointerCapture(e.pointerId)) {
        this.canvas.releasePointerCapture(e.pointerId);
      }
      this.activePointerId = null;

      if (this.erasing) {
        const erased = this.erasedCount;
        this.erasing = false;
        this.erasedCount = 0;
        if (erased > 0) {
          this.notify('erased');
        }
      }
      else if (this.current) {
        const stroke = this.current;
        this.current = null;
        this.strokes.push(stroke);
        this.redraw();
        this.component.invokeMethodAsync('OnStrokeCollectedJSAsync', stroke, this.strokes.length);
      }
    }

    private erase(point: InkPoint): void {
      const radius = Math.max(6, this.options.width * 2);
      const remaining = this.strokes.filter(stroke => !this.hits(stroke, point, radius));
      if (remaining.length !== this.strokes.length) {
        this.erasedCount += this.strokes.length - remaining.length;
        this.strokes = remaining;
        this.redraw();
      }
    }

    private hits(stroke: InkStroke, point: InkPoint, radius: number): boolean {
      const reach = radius + stroke.width / 2;
      if (stroke.points.length === 1) {
        return Math.hypot(point.x - stroke.points[0].x, point.y - stroke.points[0].y) <= reach;
      }
      for (let i = 1; i < stroke.points.length; i++) {
        if (distanceToSegment(point.x, point.y, stroke.points[i - 1], stroke.points[i]) <= reach) {
          return true;
        }
      }
      return false;
    }

    private notify(reason: string): void {
      this.component.invokeMethodAsync('OnStrokesChangedJSAsync', reason, this.strokes.length);
    }
  }

  /**
   * Attaches the inking behavior to a canvas element.
   *
   * @param canvas - The canvas element.
   * @param options - The initial tool, color, width, accepted input devices and enabled state.
   * @param component - The .NET object reference receiving the stroke notifications.
   */
  export function initialize(canvas: HTMLCanvasElement, options: InkOptions, component: any): any {
    const controller = new InkController(canvas, options, component);
    return {
      update: (value: InkOptions) => controller.update(value),
      clear: () => controller.clear(),
      getStrokes: () => controller.getStrokes(),
      setStrokes: (strokes: InkStroke[] | null) => controller.setStrokes(strokes),
      toDataUrl: (type: string) => controller.toDataUrl(type),
      dispose: () => controller.dispose(),
    };
  }
}
