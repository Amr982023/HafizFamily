import type { Person } from '../../api/endpoints';

/** One card in the tree. The numbers are the ones the stylesheet draws, so they live together. */
export const NODE_W = 158;
export const NODE_H = 148;
export const GAP_X = 22;
export const GAP_Y = 64;
const ROOT_GAP = 72;
const PAD = 26;

export interface PlacedNode {
  person: Person;
  x: number;
  y: number;
  depth: number;
}

export interface TreeEdge {
  id: string;
  from: PlacedNode;
  to: PlacedNode;
}

export interface TreeLayout {
  nodes: PlacedNode[];
  edges: TreeEdge[];
  width: number;
  height: number;
  roots: number;
  generations: number;
}

interface Branch {
  person: Person;
  depth: number;
  width: number;
  children: Branch[];
}

/**
 * Turns the flat people list into a forest of tidy rows: a parent sits above its children,
 * and children sit side by side in birth order. Laid out left to right here; the canvas
 * mirrors it so the eldest branch hangs on the right, the way the page reads.
 */
export function buildLayout(people: Person[]): TreeLayout {
  const byId = new Map(people.map((person) => [person.id, person]));
  const childrenOf = new Map<string, Person[]>();
  const roots: Person[] = [];

  for (const person of people) {
    const parent = person.parentPersonId;
    if (parent && parent !== person.id && byId.has(parent)) {
      const list = childrenOf.get(parent) ?? [];
      list.push(person);
      childrenOf.set(parent, list);
    } else {
      roots.push(person);
    }
  }

  const inBirthOrder = (a: Person, b: Person) => {
    const left = a.birthYear ?? Number.MAX_SAFE_INTEGER;
    const right = b.birthYear ?? Number.MAX_SAFE_INTEGER;
    if (left !== right) return left - right;
    return a.fullName.localeCompare(b.fullName, 'ar');
  };

  for (const list of childrenOf.values()) list.sort(inBirthOrder);
  roots.sort(inBirthOrder);

  const seen = new Set<string>();
  const build = (person: Person, depth: number): Branch => {
    seen.add(person.id);
    const children = (childrenOf.get(person.id) ?? [])
      .filter((child) => !seen.has(child.id))
      .map((child) => build(child, depth + 1));

    const inner = children.reduce((sum, child) => sum + child.width, 0) + GAP_X * Math.max(0, children.length - 1);
    return { person, depth, width: Math.max(NODE_W, inner), children };
  };

  const forest = roots.map((root) => build(root, 0));

  // A stray loop or an orphan whose parent is missing still has to show up somewhere.
  for (const person of people) {
    if (!seen.has(person.id)) forest.push(build(person, 0));
  }

  const nodes: PlacedNode[] = [];
  const edges: TreeEdge[] = [];
  let generations = 0;
  let cursor = PAD;

  const place = (branch: Branch, left: number): PlacedNode => {
    const placed: PlacedNode = {
      person: branch.person,
      x: left + (branch.width - NODE_W) / 2,
      y: PAD + branch.depth * (NODE_H + GAP_Y),
      depth: branch.depth,
    };
    nodes.push(placed);
    generations = Math.max(generations, branch.depth + 1);

    const inner = branch.children.reduce((sum, child) => sum + child.width, 0)
      + GAP_X * Math.max(0, branch.children.length - 1);
    let childLeft = left + (branch.width - inner) / 2;
    for (const child of branch.children) {
      const childPlaced = place(child, childLeft);
      edges.push({ id: `${placed.person.id}:${childPlaced.person.id}`, from: placed, to: childPlaced });
      childLeft += child.width + GAP_X;
    }
    return placed;
  };

  for (const branch of forest) {
    place(branch, cursor);
    cursor += branch.width + ROOT_GAP;
  }

  return {
    nodes,
    edges,
    width: Math.max(0, cursor - ROOT_GAP + PAD),
    height: PAD * 2 + Math.max(0, generations) * (NODE_H + GAP_Y) - (generations > 0 ? GAP_Y : 0),
    roots: forest.length,
    generations,
  };
}

/** A face with no photo: the first letters of the first two words, the way a stamp would carry them. */
export function initialsOf(fullName: string): string {
  const words = fullName.trim().split(/\s+/).filter(Boolean);
  if (words.length === 0) return '؟';
  if (words.length === 1) return words[0].slice(0, 2);
  return `${words[0][0]}${words[1][0]}`;
}
