import { useCallback, useEffect, useRef, useState } from 'react';
import type { Person } from '../../api/endpoints';
import { useImageUrl } from '../../hooks/useImage';
import { NODE_H, NODE_W, initialsOf, type TreeEdge, type TreeLayout } from './layout';
import { spouseLine } from './words';

const MIN_ZOOM = 0.3;
const MAX_ZOOM = 2.4;

const clamp = (value: number, low: number, high: number) => Math.min(high, Math.max(low, value));

const distance = (a: { x: number; y: number }, b: { x: number; y: number }) =>
  Math.hypot(a.x - b.x, a.y - b.y);

const midpoint = (a: { x: number; y: number }, b: { x: number; y: number }) => ({
  x: (a.x + b.x) / 2,
  y: (a.y + b.y) / 2,
});

interface TreeCanvasProps {
  layout: TreeLayout;
  selectedId: string | null;
  onSelect: (person: Person) => void;
}

/**
 * The tree itself: one paper surface that can be dragged, pinched and scrolled, with the ink
 * drawn underneath the cards. Everything inside moves; the page around it never does.
 */
export function TreeCanvas({ layout, selectedId, onSelect }: TreeCanvasProps) {
  const viewport = useRef<HTMLDivElement>(null);
  const [size, setSize] = useState({ w: 0, h: 0 });
  const [view, setView] = useState({ x: 0, y: 0, k: 1 });
  const [full, setFull] = useState(false);
  const [dragging, setDragging] = useState(false);

  const viewRef = useRef(view);
  viewRef.current = view;

  const pointers = useRef(new Map<number, { x: number; y: number }>());
  const captured = useRef(new Set<number>());
  const pinch = useRef<{ dist: number; mid: { x: number; y: number }; k: number; x: number; y: number } | null>(null);
  const drag = useRef<{ x: number; y: number; vx: number; vy: number } | null>(null);
  const moved = useRef(false);
  const fittedFor = useRef('');

  useEffect(() => {
    const element = viewport.current;
    if (!element) return;
    const measure = () => setSize({ w: element.clientWidth, h: element.clientHeight });
    measure();
    const observer = new ResizeObserver(measure);
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  /** `fit` shows the whole family; `start` keeps the cards readable and puts the root in the middle. */
  const placeView = useCallback((mode: 'fit' | 'start') => {
    if (!size.w || !size.h || !layout.width || layout.nodes.length === 0) return;

    const narrow = size.w < 700;
    const fitK = Math.min((size.w - 24) / layout.width, (size.h - 24) / layout.height, 1);
    const k = mode === 'fit'
      ? clamp(fitK, MIN_ZOOM, 1)
      : clamp(Math.max(fitK, narrow ? 0.84 : 0.5), MIN_ZOOM, 1);

    // When everything fits, centre it. On a phone it never does, so the root goes to the top.
    if (mode === 'fit' || k <= fitK + 0.005) {
      setView({ k, x: (size.w - layout.width * k) / 2, y: Math.max(8, (size.h - layout.height * k) / 2) });
      return;
    }

    const root = layout.nodes.find((node) => node.depth === 0) ?? layout.nodes[0];
    const rootCentre = layout.width - (root.x + NODE_W / 2);
    setView({ k, x: size.w / 2 - rootCentre * k, y: 8 });
  }, [layout, size]);

  useEffect(() => {
    const key = `${layout.nodes.length}:${size.w}x${size.h}:${full}`;
    if (fittedFor.current === key) return;
    fittedFor.current = key;
    placeView('start');
  }, [full, layout.nodes.length, placeView, size]);

  useEffect(() => {
    const element = viewport.current;
    if (!element) return;

    const onWheel = (event: WheelEvent) => {
      event.preventDefault();
      const rect = element.getBoundingClientRect();
      const px = event.clientX - rect.left;
      const py = event.clientY - rect.top;
      setView((current) => {
        const k = clamp(current.k * Math.exp(-event.deltaY * 0.0016), MIN_ZOOM, MAX_ZOOM);
        return { k, x: px - (px - current.x) * (k / current.k), y: py - (py - current.y) * (k / current.k) };
      });
    };

    element.addEventListener('wheel', onWheel, { passive: false });
    return () => element.removeEventListener('wheel', onWheel);
  }, []);

  useEffect(() => {
    if (!full) return;
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setFull(false);
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [full]);

  function zoomBy(factor: number) {
    setView((current) => {
      const k = clamp(current.k * factor, MIN_ZOOM, MAX_ZOOM);
      const cx = size.w / 2;
      const cy = size.h / 2;
      return { k, x: cx - (cx - current.x) * (k / current.k), y: cy - (cy - current.y) * (k / current.k) };
    });
  }

  /**
   * The pointer is captured only once the gesture turns into a drag: capturing on touch-down
   * would swallow the tap that opens a person's page.
   */
  function capture(event: React.PointerEvent<HTMLDivElement>) {
    if (captured.current.has(event.pointerId)) return;
    event.currentTarget.setPointerCapture(event.pointerId);
    captured.current.add(event.pointerId);
  }

  function onPointerDown(event: React.PointerEvent<HTMLDivElement>) {
    pointers.current.set(event.pointerId, { x: event.clientX, y: event.clientY });
    moved.current = false;

    if (pointers.current.size === 1) {
      drag.current = { x: event.clientX, y: event.clientY, vx: viewRef.current.x, vy: viewRef.current.y };
      setDragging(true);
    } else if (pointers.current.size === 2) {
      capture(event);
      const [a, b] = [...pointers.current.values()];
      pinch.current = { dist: distance(a, b), mid: midpoint(a, b), k: viewRef.current.k, x: viewRef.current.x, y: viewRef.current.y };
      drag.current = null;
    }
  }

  function onPointerMove(event: React.PointerEvent<HTMLDivElement>) {
    if (!pointers.current.has(event.pointerId)) return;
    pointers.current.set(event.pointerId, { x: event.clientX, y: event.clientY });

    const rect = viewport.current?.getBoundingClientRect();
    if (!rect) return;

    if (pinch.current && pointers.current.size >= 2) {
      const [a, b] = [...pointers.current.values()];
      const mid = midpoint(a, b);
      const ratio = distance(a, b) / (pinch.current.dist || 1);
      const k = clamp(pinch.current.k * ratio, MIN_ZOOM, MAX_ZOOM);
      const anchorX = pinch.current.mid.x - rect.left;
      const anchorY = pinch.current.mid.y - rect.top;
      setView({
        k,
        x: mid.x - rect.left - (anchorX - pinch.current.x) * (k / pinch.current.k),
        y: mid.y - rect.top - (anchorY - pinch.current.y) * (k / pinch.current.k),
      });
      moved.current = true;
      return;
    }

    const start = drag.current;
    if (!start) return;
    const dx = event.clientX - start.x;
    const dy = event.clientY - start.y;
    if (Math.abs(dx) + Math.abs(dy) > 5) {
      moved.current = true;
      capture(event);
    }
    setView((current) => ({ ...current, x: start.vx + dx, y: start.vy + dy }));
  }

  function onPointerUp(event: React.PointerEvent<HTMLDivElement>) {
    pointers.current.delete(event.pointerId);
    captured.current.delete(event.pointerId);
    if (pointers.current.size < 2) pinch.current = null;

    if (pointers.current.size === 0) {
      drag.current = null;
      setDragging(false);
      return;
    }

    const only = [...pointers.current.values()][0];
    drag.current = { x: only.x, y: only.y, vx: viewRef.current.x, vy: viewRef.current.y };
  }

  function onKeyDown(event: React.KeyboardEvent<HTMLDivElement>) {
    const step = 48;
    const moves: Record<string, [number, number]> = {
      ArrowLeft: [step, 0], ArrowRight: [-step, 0], ArrowUp: [0, step], ArrowDown: [0, -step],
    };
    if (event.key === '+' || event.key === '=') { zoomBy(1.2); return; }
    if (event.key === '-') { zoomBy(1 / 1.2); return; }
    const move = moves[event.key];
    if (!move) return;
    event.preventDefault();
    setView((current) => ({ ...current, x: current.x + move[0], y: current.y + move[1] }));
  }

  return (
    <div
      ref={viewport}
      className={`tree${dragging ? ' is-dragging' : ''}${full ? ' is-full' : ''}`}
      onPointerDown={onPointerDown}
      onPointerMove={onPointerMove}
      onPointerUp={onPointerUp}
      onPointerCancel={onPointerUp}
      onKeyDown={onKeyDown}
      tabIndex={0}
      role="group"
      aria-label="شجرة العيلة — اسحب بتقول نقل، وبإصبعين تقريب"
    >
      <div
        className="tree__world"
        style={{ width: layout.width, height: layout.height, transform: `translate3d(${view.x}px, ${view.y}px, 0) scale(${view.k})` }}
      >
        <svg className="tree__ink" width={layout.width} height={layout.height} aria-hidden="true">
          {layout.edges.map((edge) => (
            <Ink key={edge.id} edge={edge} width={layout.width} />
          ))}
        </svg>

        {layout.nodes.map((node) => (
          <button
            key={node.person.id}
            type="button"
            className={`tree__node${selectedId === node.person.id ? ' is-on' : ''}${node.person.deathYear ? ' is-late' : ''}`}
            style={{ left: layout.width - node.x - NODE_W, top: node.y }}
            onClick={() => { if (!moved.current) onSelect(node.person); }}
            title={`${node.person.fullName}${node.person.relation ? ` — ${node.person.relation}` : ''}`}
          >
            <Face person={node.person} />
            <span className="tree__name">{node.person.fullName}</span>
            <span className="tree__rel">{relationLine(node.person)}</span>
            <span className="tree__spouse">{spouseLine(node.person)}</span>
          </button>
        ))}
      </div>

      <div className="tree__controls">
        <button type="button" className="tree__btn" onClick={() => zoomBy(1.25)} aria-label="قرّب">+</button>
        <button type="button" className="tree__btn" onClick={() => zoomBy(1 / 1.25)} aria-label="بعّد">−</button>
        <button type="button" className="tree__btn tree__btn--wide" onClick={() => placeView('fit')} aria-label="الشجرة كلها">الكل</button>
        <button type="button" className="tree__btn" onClick={() => setFull((value) => !value)} aria-label={full ? 'ارجع للدفتر' : 'الشجرة على قد الشاشة'}>
          {full ? '×' : '⤢'}
        </button>
      </div>

      <div className="tree__hint">اسحب · قرّب بإصبعين</div>
    </div>
  );
}

function relationLine(person: Person): string {
  if (person.relation) return person.relation;
  if (person.birthYear) return String(person.birthYear);
  return '';
}

function Face({ person }: { person: Person }) {
  const url = useImageUrl(person.photoImageId, true);
  return (
    <span className="tree__face">
      {url ? <img src={url} alt="" /> : <span className="tree__initials">{initialsOf(person.fullName)}</span>}
    </span>
  );
}

/** One branch: a pair of strokes so the line looks drawn with the same pen as the rest of the notebook. */
function Ink({ edge, width }: { edge: TreeEdge; width: number }) {
  const x1 = width - (edge.from.x + NODE_W / 2);
  const y1 = edge.from.y + NODE_H;
  const x2 = width - (edge.to.x + NODE_W / 2);
  const y2 = edge.to.y;

  const seed = hash(edge.id);
  const drop = y1 + (y2 - y1) * 0.54;
  const wobble = (step: number) => Math.sin(seed + step * 1.7) * 2.4;
  const path = `M ${x1} ${y1} C ${x1 + wobble(1)} ${drop}, ${x2 + wobble(2)} ${drop}, ${x2} ${y2}`;

  return (
    <g>
      <path d={path} className="tree__stroke" />
      <path d={path} className="tree__stroke tree__stroke--faint" transform="translate(0.9 0.7)" />
      <circle cx={x1} cy={y1} r={1.9} className="tree__knot" />
    </g>
  );
}

function hash(text: string): number {
  let value = 0;
  for (let i = 0; i < text.length; i += 1) value = (value * 31 + text.charCodeAt(i)) % 100003;
  return value;
}
