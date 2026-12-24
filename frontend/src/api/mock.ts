/**
 * Demo-only stub so the screens can be reviewed without a database.
 * Enabled by VITE_DEMO=1 at build time; it is never part of a normal build.
 */
const now = new Date().toISOString();
const people = [
  { id: 'p1', fullName: 'الحاج عبد الحفيظ', memberId: null, parentPersonId: null, birthYear: 1928, deathYear: 2017, relation: 'الجد', city: 'القاهرة', note: 'أصل العيلة' },
  { id: 'p2', fullName: 'عم محمود', memberId: null, parentPersonId: 'p1', birthYear: 1952, deathYear: null, relation: 'الابن الكبير', city: 'الجيزة', note: null },
  { id: 'p3', fullName: 'ست سعاد', memberId: null, parentPersonId: 'p1', birthYear: 1950, deathYear: null, relation: 'البنت الكبيرة', city: 'الإسكندرية', note: null },
  { id: 'p4', fullName: 'كريم محمود', memberId: null, parentPersonId: 'p2', birthYear: 1994, deathYear: null, relation: 'حفيد', city: 'القاهرة', note: null },
  { id: 'p5', fullName: 'هدى', memberId: null, parentPersonId: 'p2', birthYear: 1985, deathYear: null, relation: 'حفيدة', city: 'القاهرة', note: null },
];

const routes: Array<[RegExp, unknown]> = [
  [/\/api\/posts/, [
    { id: 'a1', authorId: 'm1', authorName: 'عم محمود', body: 'اللمة عندنا الجمعة الجاية بعد المغرب في بيتنا. كل واحد يجيب معاه حاجة، واللي عنده صور قديمة يجيبها.', createdAt: now, imageIds: [], reactions: 12, comments: 3, mine: false },
    { id: 'a2', authorId: 'm2', authorName: 'هدى', body: 'مبروك لمريم، نجحت ودخلت هندسة. عقبال كل ولاد العيلة.', createdAt: now, imageIds: [], reactions: 9, comments: 2, mine: false },
  ]],
  [/\/api\/dishes\/winner/, { id: 'd1', name: 'فتة باللحمة', note: null, ownerId: 'm3', ownerName: 'عمتو فاطمة', imageId: '', votes: 14, votedByMe: false, createdAt: now }],
  [/\/api\/dishes/, [
    { id: 'd1', name: 'فتة باللحمة', note: null, ownerId: 'm3', ownerName: 'عمتو فاطمة', imageId: '', votes: 14, votedByMe: true, createdAt: now },
    { id: 'd2', name: 'كباب حلة', note: 'بالسمنة', ownerId: 'm1', ownerName: 'عم محمود', imageId: '', votes: 11, votedByMe: false, createdAt: now },
    { id: 'd3', name: 'محشي ورق عنب', note: null, ownerId: 'm4', ownerName: 'ست سعاد', imageId: '', votes: 8, votedByMe: false, createdAt: now },
  ]],
  [/\/api\/memories\/years/, [2026, 2019, 2003, 1987, 1965]],
  [/\/api\/memories\/games/, [
    { id: 'g1', imageId: '', hint: 'صورة من ١٩٧٤', guessCount: 3, answer: null, revealed: false, mine: false },
  ]],
  [/\/api\/memories\/stories/, [
    { id: 's1', weekKey: '2026-W52', title: 'حكاية بيت الجد', speakerName: 'ست سعاد', audioId: '', durationSeconds: 420 },
  ]],
  [/\/api\/memories/, [
    { id: 'mm1', year: 1987, title: 'أول لمّة في بيت الجد', body: 'الصورة دي كانت في درج المطبخ عند عمتي ٣٠ سنة.', createdByName: 'عم محمود', imageIds: [], createdAt: now },
    { id: 'mm2', year: 2026, title: 'لمّة رمضان', body: '', createdByName: 'هدى', imageIds: [], createdAt: now },
  ]],
  [/\/api\/chat/, [
    { id: 'c1', authorId: 'm1', authorName: 'عم محمود', body: 'العزومة الجمعة بعد المغرب. اللي جاي يقول عشان نعرف العدد.', createdAt: now, replyToId: null, replyPreview: null, reactions: ['👍', '❤️'], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
    { id: 'c2', authorId: 'm2', authorName: 'هدى', body: 'أنا جاية، وهجيب معايا الحلو.', createdAt: now, replyToId: 'c1', replyPreview: 'العزومة الجمعة بعد المغرب', reactions: ['❤️'], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
    { id: 'c3', authorId: 'demo', authorName: 'أمين العيلة', body: 'تمام، أنا معايا الكاميرا وهصوّر اللمة.', createdAt: now, replyToId: null, replyPreview: null, reactions: [], deleted: false, deletedByAdmin: false, canDelete: true, deleteDeadline: now },
  ]],
  [/\/api\/tree\/p\d/, { person: people[1], children: [people[3], people[4]], siblings: [people[2]], photoCount: 14, memoryCount: 3 }],
  [/\/api\/tree/, people],
  [/\/api\/calendar\/upcoming/, {
    events: [{ id: 'e1', title: 'لمّة الشهر', startsAt: now, place: 'بيت عم محمود', kind: 'Gathering', createdByName: 'عم محمود', yes: 14, no: 2, maybe: 3, headcount: 17, myAnswer: null, cancelled: false }],
    birthdays: [{ memberId: 'm4', name: 'ست سعاد', birthDate: '1950-01-03', turning: 77 }],
  }],
  [/\/api\/calendar/, [{ id: 'e1', title: 'لمّة الشهر', startsAt: now, place: 'بيت عم محمود', kind: 'Gathering', createdByName: 'عم محمود', yes: 14, no: 2, maybe: 3, headcount: 17, myAnswer: 'Yes', cancelled: false }]],
  [/\/api\/directory\/numbers/, [
    { memberId: 'm1', name: 'عم محمود', phone: '01000000001', branch: 'فرع محمود', optedIn: true },
    { memberId: 'm2', name: 'هدى', phone: null, branch: 'فرع محمود', optedIn: false },
  ]],
  [/\/api\/directory\/trust/, [
    { id: 't1', category: 'Doctor', name: 'د. سامي عبد الله', area: 'المهندسين', phone: null, note: 'جرّبناه في العيلة كلها', usedByName: 'هدى', createdAt: now },
  ]],
  [/\/api\/directory\/map/, [{ memberId: 'm1', name: 'عم محمود', city: 'الجيزة', branch: 'فرع محمود' }, { memberId: 'm4', name: 'ست سعاد', city: 'الإسكندرية', branch: 'فرع نادية' }]],
  [/\/api\/market/, [
    { id: 'k1', title: 'طربيزة سفرة خشب', description: '٦ كراسي، حالة كويسة', price: 2500, lendOnly: false, imageId: null, ownerName: 'كريم', ownerId: 'm5', status: 'Open', createdAt: now, mine: false },
  ]],
];

export function installMockApi() {
  const original = window.fetch;
  window.fetch = async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = typeof input === 'string' ? input : input instanceof URL ? input.toString() : input.url;
    if (!url.includes('/api/')) return original(input, init);
    const match = routes.find(([pattern]) => pattern.test(url));
    const body = match ? match[1] : null;
    return new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } });
  };
}
