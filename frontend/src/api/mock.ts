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
  { id: 'p6', fullName: 'مريم محمود', memberId: null, parentPersonId: 'p2', birthYear: 2026, deathYear: null, relation: 'حفيدة', city: 'القاهرة', note: null },
];

const routes: Array<[RegExp, unknown]> = [
  [/\/api\/notifications/, {
    unread: 3,
    items: [
      { id: 'n1', kind: 'ChatReply', section: 'chat', title: 'هدى ردّت عليك في الكلام', body: 'أنا جاية، وهجيب معايا الحلو.', targetId: 'c1', createdAt: now, unread: true },
      { id: 'n2', kind: 'EventNew', section: 'calendar', title: 'مناسبة جديدة: لمّة الشهر', body: '٢٦ ديسمبر · بيت عم محمود', targetId: 'e1', createdAt: now, unread: true },
      { id: 'n3', kind: 'MemberPending', section: 'admin', title: 'يوسف محمود مستني تفعيل', body: 'youssef@dafter.local', targetId: 'm9', createdAt: now, unread: true },
      { id: 'n4', kind: 'MemoryNew', section: 'memories', title: 'ذكرى جديدة: أول لمّة في بيت الجد', body: 'سنة ١٩٨٧', targetId: 'mm1', createdAt: now, unread: false },
    ],
  }],
  [/\/api\/posts/, [
    { id: 'a1', authorId: 'm1', authorName: 'عم محمود', body: 'اللمة عندنا الجمعة الجاية بعد المغرب في بيتنا. كل واحد يجيب معاه حاجة، واللي عنده صور قديمة يجيبها.', createdAt: now, imageIds: [], reactions: 12, comments: 3, mine: false, likedByMe: false },
    { id: 'a2', authorId: 'm2', authorName: 'هدى', body: 'مبروك لمريم، نجحت ودخلت هندسة. عقبال كل ولاد العيلة.', createdAt: now, imageIds: [], reactions: 9, comments: 2, mine: false, likedByMe: true },
  ]],
  [/\/api\/admin\/pending/, []],
  [/\/api\/book\/[0-9]+\/summary/, { year: 2026, members: 12, memories: 5, photos: 14, dishes: 9, events: 6 }],
  [/\/api\/members\/choices/, [{ id: 'm1', name: 'عم محمود' }, { id: 'm2', name: 'هدى' }, { id: 'm3', name: 'عمتو فاطمة' }, { id: 'm4', name: 'ست سعاد' }]],
  [/\/api\/posts\/[^/]+\/comments/, [{ id: 'k1', authorName: 'هدى', authorId: 'm2', body: 'إن شاء الله جايين.', createdAt: now }, { id: 'k2', authorName: 'كريم', authorId: 'm3', body: 'هجيب الحلو معايا.', createdAt: now }]],
  [/\/api\/posts\/[^/]+\/reactions/, [{ memberId: 'm2', name: 'هدى' }, { memberId: 'm4', name: 'ست سعاد' }]],
  [/\/api\/dishes\/[^/]+\/comments/, [{ id: 'k3', authorName: 'عم محمود', authorId: 'm1', body: 'تسلم إيدك.', createdAt: now }]],
  [/\/api\/memories\/[^/]+\/comments/, [{ id: 'k4', authorName: 'هدى', authorId: 'm2', body: 'صورة غالية أوي.', createdAt: now }]],
  [/\/api\/dishes\/winner/, { id: 'd1', name: 'فتة باللحمة', note: null, ownerId: 'm3', ownerName: 'عمتو فاطمة', imageId: '', votes: 14, votedByMe: false, createdAt: now, likes: 6, likedByMe: false, comments: 2 }],
  [/\/api\/dishes/, [
    { id: 'd1', name: 'فتة باللحمة', note: null, ownerId: 'm3', ownerName: 'عمتو فاطمة', imageId: '', votes: 14, votedByMe: true, createdAt: now, likes: 6, likedByMe: false, comments: 2 },
    { id: 'd2', name: 'كباب حلة', note: 'بالسمنة', ownerId: 'm1', ownerName: 'عم محمود', imageId: '', votes: 11, votedByMe: false, createdAt: now, likes: 3, likedByMe: true, comments: 1 },
    { id: 'd3', name: 'محشي ورق عنب', note: null, ownerId: 'm4', ownerName: 'ست سعاد', imageId: '', votes: 8, votedByMe: false, createdAt: now, likes: 2, likedByMe: false, comments: 0 },
  ]],
  [/\/api\/memories\/years/, [2026, 2019, 2003, 1987, 1965]],
  [/\/api\/memories\/games/, [
    { id: 'g1', imageId: '', hint: 'صورة من ١٩٧٤', guessCount: 3, answer: null, revealed: false, mine: false },
  ]],
  [/\/api\/memories\/stories/, [
    { id: 's1', weekKey: '2026-W52', title: 'حكاية بيت الجد', speakerName: 'ست سعاد', audioId: '', durationSeconds: 420 },
  ]],
  [/\/api\/memories/, [
    { id: 'mm1', year: 1987, title: 'أول لمّة في بيت الجد', body: 'الصورة دي كانت في درج المطبخ عند عمتي ٣٠ سنة.', createdByName: 'عم محمود', imageIds: ['img-a', 'img-b', 'img-c'], createdAt: now, likes: 7, likedByMe: false, comments: 2 },
    { id: 'mm2', year: 2026, title: 'لمّة رمضان', body: '', createdByName: 'هدى', imageIds: [], createdAt: now, likes: 0, likedByMe: false, comments: 0 },
    { id: 'mm3', year: 2004, title: 'عيد في البلد', body: '', createdByName: 'ست سعاد', imageIds: ['img-b'], createdAt: now, likes: 4, likedByMe: true, comments: 1 },
    { id: 'mm4', year: 1998, title: 'يوم ما اتولدت', body: '', createdByName: 'عم محمود', imageIds: ['img-c', 'img-a'], createdAt: now, likes: 9, likedByMe: false, comments: 3 },
    { id: 'mm5', year: 2019, title: 'فرح مريم', body: '', createdByName: 'كريم', imageIds: ['img-a'], createdAt: now, likes: 5, likedByMe: false, comments: 0 },
  ]],
  [/\/api\/chat/, [
    { id: 'c1', authorId: 'm1', authorName: 'عم محمود', body: 'العزومة الجمعة بعد المغرب. اللي جاي يقول عشان نعرف العدد.', createdAt: now, replyToId: null, replyPreview: null, reactions: ['👍', '❤️'], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
    { id: 'c2', authorId: 'm2', authorName: 'هدى', body: 'أنا جاية، وهجيب معايا الحلو.', createdAt: now, replyToId: 'c1', replyPreview: 'العزومة الجمعة بعد المغرب', reactions: ['❤️'], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
    { id: 'c3', authorId: 'demo', authorName: 'أمين العيلة', body: 'تمام، أنا معايا الكاميرا وهصوّر اللمة وأحطها في الذكريات.', createdAt: now, replyToId: null, replyPreview: null, reactions: ['👍'], deleted: false, deletedByAdmin: false, canDelete: true, deleteDeadline: now },
    { id: 'c4', authorId: 'm3', authorName: 'كريم', body: 'وأنا هجيب الطربيزة والكراسي.', createdAt: now, replyToId: null, replyPreview: null, reactions: [], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
    { id: 'c5', authorId: 'm4', authorName: 'ست سعاد', body: 'ربنا يخليكم. أنا مش هقدر أجي، بس ابعتوا ليا الصور.', createdAt: now, replyToId: 'c1', replyPreview: 'اللي جاي يقول عشان نعرف العدد', reactions: ['❤️'], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
    { id: 'c6', authorId: 'm5', authorName: 'يوسف', body: 'هعدي على تيتة وأجيبها معايا.', createdAt: now, replyToId: null, replyPreview: null, reactions: ['👍', '❤️'], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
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
