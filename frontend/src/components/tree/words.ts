import type { Person } from '../../api/endpoints';

/**
 * «زوجته» for a man, «زوجها» for a woman. When the site does not know which, the spouse is
 * named without a possessive rather than guessed from the name.
 */
export function spouseLine(person: Person): string {
  if (!person.spouseName) return '';
  if (person.gender === 'Male') return `زوجته ${person.spouseName}`;
  if (person.gender === 'Female') return `زوجها ${person.spouseName}`;
  return person.spouseName;
}

/** The same words on the person page, where there is room to spell out the unknown case. */
export function spousePageLine(person: Person): string {
  if (!person.spouseName) return '';
  if (person.gender === 'Male') return `زوجته ${person.spouseName}`;
  if (person.gender === 'Female') return `زوجها ${person.spouseName}`;
  return `الزوج/الزوجة: ${person.spouseName}`;
}
