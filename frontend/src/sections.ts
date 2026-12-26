export type SectionKey =
  | 'feed' | 'kitchen' | 'memories' | 'chat' | 'tree' | 'calendar'
  | 'numbers' | 'trust' | 'map' | 'market' | 'book' | 'admin';

export interface Section {
  key: SectionKey;
  label: string;
  path: string;
  colour: string;
  description: string;
  icon: string;
  /** Only the admin sees this section, in the rail and on its route. */
  adminOnly?: boolean;
}

/** The eleven tabs. Order is the order of the rail, right to left in the notebook. */
export const SECTIONS: Section[] = [
  {
    key: 'feed', label: 'البيت', path: '/', colour: 'var(--tab-feed)',
    description: 'كل اللي بيحصل في العيلة: كلام، صور، خبر حلو، ولمّة جاية. أول صفحة بتفتح عليها.',
    icon: 'M4 7h16M4 12h16M4 17h11',
  },
  {
    key: 'kitchen', label: 'المطبخ', path: '/kitchen', colour: 'var(--tab-kitchen)',
    description: 'أكل العيلة اللي بيتعمل بجد. صوّر الطبق واكتب اسمه، والعيلة بتصوّت — واللي بياخد أعلى أصوات بيدخل دفتر السنة.',
    icon: 'M5 11h14a7 7 0 0 1-14 0ZM3.5 11h17M9 7c0-1.6 1-2 1-3',
  },
  {
    key: 'memories', label: 'ذكريات', path: '/memories', colour: 'var(--tab-memories)',
    description: 'كل سنة ليها صفحة. صورة وسنة وكلمة — واللي عنده صورة قديمة في درج، يحطها هنا قبل ما تضيع.',
    icon: 'M4 4h16v16H4ZM9 9.5a1.6 1.6 0 1 0 0-.1M5 17l4.5-4.5L14 17',
  },
  {
    key: 'chat', label: 'الدردشة', path: '/chat', colour: 'var(--tab-chat)',
    description: 'كلام العيلة اليومي. رد، وتفاعل، وامسح رسالتك في أول ٥ دقايق — وبعدها تفضل في مكانها.',
    icon: 'M20 12a7.5 7.5 0 0 1-11 6.7L4.5 20l1.3-4.3A7.5 7.5 0 1 1 20 12Z',
  },
  {
    key: 'tree', label: 'الشجرة', path: '/tree', colour: 'var(--tab-tree)',
    description: 'من الجد عبد الحفيظ لحد آخر مولود. اضغط على أي اسم تفتح صفحة صاحبه.',
    icon: 'M9 3h6v5H9ZM3 15h6v5H3ZM15 15h6v5h-6ZM12 8v4M6 15v-2h12v2',
  },
  {
    key: 'calendar', label: 'تقويم', path: '/calendar', colour: 'var(--tab-calendar)',
    description: 'أعياد الميلاد والمناسبات واللمّات، كلها في صفحة واحدة — والتذكير بيوصل قبلها.',
    icon: 'M3.5 5h17v15.5h-17ZM3.5 10h17M8 3v4M16 3v4',
  },
  {
    key: 'numbers', label: 'الأرقام', path: '/numbers', colour: 'var(--tab-numbers)',
    description: 'أرقام العيلة — اللي عايز يحط رقمه يحطه، واللي مش عايز محدش بيشوفه.',
    icon: 'M6 3h9l4 4v14H6ZM15 3v4h4M9 12h6M9 16h4',
  },
  {
    key: 'trust', label: 'الدليل', path: '/trust', colour: 'var(--tab-trust)',
    description: 'دكاترة وصنايعية ومطاعم جرّبها حد من العيلة بنفسه.',
    icon: 'M12 3.5 19 6v6c0 4.2-3 7-7 8.5C8 19 5 16.2 5 12V6ZM9 12l2.2 2.2L15.5 10',
  },
  {
    key: 'map', label: 'خريطة', path: '/map', colour: 'var(--tab-map)',
    description: 'مين ساكن فين، عشان أي حد يعدي يسلّم.',
    icon: 'M9 4 3.5 6.2v13.3L9 17.3l6 2.2 5.5-2.2V4L15 6.2ZM9 4v13.3M15 6.2v13.3',
  },
  {
    key: 'market', label: 'السوق', path: '/market', colour: 'var(--tab-market)',
    description: 'حاجات للبيع أو للإعارة بين أفراد العيلة.',
    icon: 'M4 8h16l-1.3 11.2H5.3ZM8.6 8V6.4a3.4 3.4 0 0 1 6.8 0V8',
  },
  {
    key: 'admin', label: 'الإدارة', path: '/admin', colour: 'var(--tab-admin)', adminOnly: true,
    description: 'الطلبات المستنية على الباب، والأعضاء اللي جوه. الأدمن بس اللي بيشوف الصفحة دي.',
    icon: 'M12 3.5 5 6.5v5c0 4 2.9 6.6 7 8 4.1-1.4 7-4 7-8v-5ZM9.4 12.2l1.9 1.9 3.5-3.6',
  },
  {
    key: 'book', label: 'الدفتر', path: '/book', colour: 'var(--tab-book)',
    description: 'آخر السنة الموقع بيطلّع دفتر مطبوع: الذكريات والأطباق والمناسبات والصور، في كتاب واحد.',
    icon: 'M4 5.5A2.5 2.5 0 0 1 6.5 3H19v15H6.5A2.5 2.5 0 0 0 4 20.5ZM4 5.5v15',
  },
];

export const sectionByPath = (path: string): Section =>
  SECTIONS.find((s) => s.path === path) ?? SECTIONS[0];
