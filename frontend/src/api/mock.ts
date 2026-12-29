/**
 * Demo-only stub so the screens can be reviewed without a database.
 * Enabled by VITE_DEMO=1 at build time; it is never part of a normal build.
 *
 * Faces are drawn on a canvas here: the demo has no image store, and a tree is hard to
 * judge without photos in it. Every real photo comes from /api/images in the real site.
 */
const now = new Date().toISOString();

const people = [
  { id: 'p1', fullName: 'الحاج عبد الحفيظ', memberId: null, parentPersonId: null, birthYear: 1928, deathYear: 2017, relation: 'الجد', city: 'القاهرة', note: 'أصل العيلة. البيت اللي في الحلمية اتفتح سنة ١٩٥٢.', photoImageId: 'ph-1', gender: 'Male', spouseName: 'ست زينب' },
  { id: 'p2', fullName: 'محمود عبد الحفيظ', memberId: null, parentPersonId: 'p1', birthYear: 1952, deathYear: null, relation: 'الابن الكبير', city: 'الجيزة', note: null, photoImageId: 'ph-2', gender: 'Male', spouseName: 'نوال' },
  { id: 'p3', fullName: 'سعاد عبد الحفيظ', memberId: null, parentPersonId: 'p1', birthYear: 1950, deathYear: null, relation: 'البنت الكبيرة', city: 'الإسكندرية', note: null, photoImageId: 'ph-3', gender: 'Female', spouseName: 'سيد عبد الله' },
  { id: 'p4', fullName: 'نادية عبد الحفيظ', memberId: null, parentPersonId: 'p1', birthYear: 1958, deathYear: null, relation: 'البنت الصغيرة', city: 'القاهرة', note: null, photoImageId: null, gender: 'Female', spouseName: 'محسن' },
  { id: 'p5', fullName: 'كريم محمود', memberId: null, parentPersonId: 'p2', birthYear: 1994, deathYear: null, relation: 'حفيد', city: 'القاهرة', note: null, photoImageId: 'ph-5', gender: 'Male', spouseName: 'منى' },
  { id: 'p6', fullName: 'هدى محمود', memberId: null, parentPersonId: 'p2', birthYear: 1985, deathYear: null, relation: 'حفيدة', city: 'القاهرة', note: null, photoImageId: 'ph-6', gender: 'Female', spouseName: 'أيمن' },
  { id: 'p7', fullName: 'مريم محمود', memberId: null, parentPersonId: 'p2', birthYear: 1988, deathYear: null, relation: 'حفيدة', city: 'القاهرة', note: null, photoImageId: null, gender: 'Female', spouseName: null },
  { id: 'p8', fullName: 'فاطمة سيد', memberId: null, parentPersonId: 'p3', birthYear: 1986, deathYear: null, relation: 'حفيدة', city: 'الإسكندرية', note: null, photoImageId: 'ph-8', gender: 'Female', spouseName: 'حسن' },
  { id: 'p9', fullName: 'نيرة سيد', memberId: null, parentPersonId: 'p3', birthYear: 1990, deathYear: null, relation: 'حفيدة', city: 'الإسكندرية', note: null, photoImageId: null, gender: 'Female', spouseName: null },
  { id: 'p10', fullName: 'يوسف كريم', memberId: null, parentPersonId: 'p5', birthYear: 2020, deathYear: null, relation: 'ابن كريم', city: 'القاهرة', note: null, photoImageId: 'ph-10', gender: 'Male', spouseName: null },
  { id: 'p11', fullName: 'ليلى كريم', memberId: null, parentPersonId: 'p5', birthYear: 2022, deathYear: null, relation: 'بنت كريم', city: 'القاهرة', note: null, photoImageId: null, gender: 'Female', spouseName: null },
  { id: 'p12', fullName: 'عمر كريم', memberId: null, parentPersonId: 'p5', birthYear: 2024, deathYear: null, relation: 'ابن كريم', city: 'القاهرة', note: null, photoImageId: null, gender: 'Male', spouseName: null },
  { id: 'p13', fullName: 'ملك سيد', memberId: null, parentPersonId: 'p8', birthYear: 2015, deathYear: null, relation: 'حفيدة الحفيد', city: 'الإسكندرية', note: null, photoImageId: 'ph-13', gender: 'Female', spouseName: null },
  { id: 'p14', fullName: 'أحمد سيد', memberId: null, parentPersonId: 'p8', birthYear: 2018, deathYear: null, relation: 'حفيد الحفيد', city: 'الإسكندرية', note: null, photoImageId: null, gender: 'Male', spouseName: null },
];

type DemoMemory = {
  id: string; year: number; month: number | null; day: number | null; title: string; body: string; createdByName: string;
  imageIds: string[]; videoIds: string[]; createdAt: string; likes: number; likedByMe: boolean; comments: number;
  mine: boolean; coverImageId: string | null;
};

/** The demo shelf. Mutable, so the edit screen has something real to save into. */
const memoryRows: DemoMemory[] = [
  { id: 'mm1', year: 1987, month: 4, day: 12, title: 'أول لمّة في بيت الجد', body: 'الصورة دي كانت في درج المطبخ عند عمتي ٣٠ سنة.', createdByName: 'محمود عبد الحفيظ', imageIds: ['img-a', 'img-b', 'img-c'], videoIds: ['vid-1'], createdAt: now, likes: 7, likedByMe: false, comments: 2, mine: false, coverImageId: 'img-b' },
  { id: 'mm2', year: 2026, month: null, day: null, title: 'لمّة رمضان', body: '', createdByName: 'أمين العيلة', imageIds: [], videoIds: [], createdAt: now, likes: 0, likedByMe: false, comments: 0, mine: true, coverImageId: null },
  { id: 'mm3', year: 2004, month: 1, day: null, title: 'عيد في البلد', body: '', createdByName: 'سعاد عبد الحفيظ', imageIds: ['img-b'], videoIds: [], createdAt: now, likes: 4, likedByMe: true, comments: 1, mine: false, coverImageId: 'img-b' },
  { id: 'mm4', year: 1998, month: 6, day: 29, title: 'يوم ما اتولدت', body: '', createdByName: 'محمود عبد الحفيظ', imageIds: ['img-c', 'img-a'], videoIds: [], createdAt: now, likes: 9, likedByMe: false, comments: 3, mine: false, coverImageId: 'img-c' },
  { id: 'mm5', year: 2019, month: 8, day: null, title: 'فرح مريم', body: '', createdByName: 'كريم', imageIds: ['img-a'], videoIds: [], createdAt: now, likes: 5, likedByMe: false, comments: 0, mine: true, coverImageId: 'img-a' },
];

/** The demo's door and room: who is waiting to be let in, and who is already inside. */
const pendingRows: Array<{ id: string; fullName: string; email: string; createdAt: string; emailVerified: boolean; hasContent: boolean }> = [
  { id: 'm9', fullName: 'يوسف محمود', email: 'youssef@dafter.local', createdAt: '2026-12-23T10:00:00Z', emailVerified: true, hasContent: false },
  { id: 'm10', fullName: 'نيرة سيد', email: 'nira@dafter.local', createdAt: '2026-12-24T18:30:00Z', emailVerified: false, hasContent: false },
];

const activeRows: Array<{ id: string; fullName: string; email: string; role: string; createdAt: string; activatedAt: string | null }> = [
  { id: 'demo', fullName: 'أمين العيلة', email: 'demo@dafter.local', role: 'Admin', createdAt: '2026-01-04T09:00:00Z', activatedAt: '2026-01-04T09:00:00Z' },
  { id: 'm1', fullName: 'محمود عبد الحفيظ', email: 'mahmoud@dafter.local', role: 'Member', createdAt: '2026-02-11T09:00:00Z', activatedAt: '2026-02-11T12:00:00Z' },
  { id: 'm4', fullName: 'سعاد عبد الحفيظ', email: 'souad@dafter.local', role: 'Member', createdAt: '2026-03-02T09:00:00Z', activatedAt: '2026-03-03T08:00:00Z' },
];

/** The demo's members. Mutable, so setting a birthday from the calendar really lands. */
const demoMembers: Array<{ id: string; name: string; birthDate: string | null }> = [
  { id: 'm1', name: 'محمود عبد الحفيظ', birthDate: '1952-03-08' },
  { id: 'm2', name: 'هدى', birthDate: null },
  { id: 'm3', name: 'فاطمة سيد', birthDate: null },
  { id: 'm4', name: 'سعاد عبد الحفيظ', birthDate: '1950-01-03' },
];

const routes: Array<[RegExp, unknown]> = [
  [/\/api\/notifications/, {
    unread: 3,
    items: [
      { id: 'n1', kind: 'ChatReply', section: 'chat', title: 'هدى ردّت عليك في الدردشة', body: 'أنا جاية، وهجيب معايا الحلو.', targetId: 'c1', createdAt: now, unread: true },
      { id: 'n2', kind: 'EventNew', section: 'calendar', title: 'مناسبة جديدة: لمّة الشهر', body: '٢٦ ديسمبر · بيت عم محمود', targetId: 'e1', createdAt: now, unread: true },
      { id: 'n3', kind: 'MemberPending', section: 'admin', title: 'يوسف محمود مستني تفعيل', body: 'youssef@dafter.local', targetId: 'm9', createdAt: now, unread: true },
      { id: 'n4', kind: 'MemoryNew', section: 'memories', title: 'ذكرى جديدة: أول لمّة في بيت الجد', body: 'سنة ١٩٨٧', targetId: 'mm1', createdAt: now, unread: false },
    ],
  }],
  [/\/api\/posts/, [
    { id: 'a1', authorId: 'm1', authorName: 'محمود عبد الحفيظ', body: 'اللمة عندنا الجمعة الجاية بعد المغرب في بيتنا. كل واحد يجيب معاه حاجة، واللي عنده صور قديمة يجيبها.', createdAt: now, imageIds: [], reactions: 12, comments: 3, mine: false, likedByMe: false },
    { id: 'a2', authorId: 'm2', authorName: 'هدى', body: 'مبروك لمريم، نجحت ودخلت هندسة. عقبال كل ولاد العيلة.', createdAt: now, imageIds: [], reactions: 9, comments: 2, mine: false, likedByMe: true },
    { id: 'a3', authorId: 'demo', authorName: 'أمين العيلة', body: 'الصور القديمة اللي كانت في الدرج حطيتها في الذكريات. اللي عنده صورة زيادة يبعتها.', createdAt: now, imageIds: [], reactions: 4, comments: 0, mine: true, likedByMe: false },
  ]],
  [/\/api\/admin\/pending/, []],
  [/\/api\/book\/[0-9]+\/summary/, { year: 2026, members: 12, memories: 5, photos: 14, dishes: 9, events: 6 }],
  [/\/api\/members\/choices/, demoMembers],
  [/\/api\/posts\/[^/]+\/comments/, [{ id: 'k1', authorName: 'هدى', authorId: 'm2', body: 'إن شاء الله جايين.', createdAt: now }, { id: 'k2', authorName: 'كريم', authorId: 'm3', body: 'هجيب الحلو معايا.', createdAt: now }]],
  [/\/api\/posts\/[^/]+\/reactions/, [{ memberId: 'm2', name: 'هدى' }, { memberId: 'm4', name: 'سعاد' }]],
  [/\/api\/dishes\/[^/]+\/comments/, [{ id: 'k3', authorName: 'محمود', authorId: 'm1', body: 'تسلم إيدك.', createdAt: now }]],
  [/\/api\/memories\/[^/]+\/comments/, [{ id: 'k4', authorName: 'هدى', authorId: 'm2', body: 'صورة غالية أوي.', createdAt: now }]],
  [/\/api\/dishes\/winner/, { id: 'd1', name: 'فتة باللحمة', note: null, ownerId: 'm3', ownerName: 'فاطمة سيد', imageId: '', votes: 14, votedByMe: false, createdAt: now, likes: 6, likedByMe: false, comments: 2 }],
  [/\/api\/dishes/, [
    { id: 'd1', name: 'فتة باللحمة', note: null, ownerId: 'm3', ownerName: 'فاطمة سيد', imageId: '', votes: 14, votedByMe: true, createdAt: now, likes: 6, likedByMe: false, comments: 2 },
    { id: 'd2', name: 'كباب حلة', note: 'بالسمنة', ownerId: 'm1', ownerName: 'محمود عبد الحفيظ', imageId: '', votes: 11, votedByMe: false, createdAt: now, likes: 3, likedByMe: true, comments: 1 },
    { id: 'd3', name: 'محشي ورق عنب', note: null, ownerId: 'm4', ownerName: 'سعاد عبد الحفيظ', imageId: '', votes: 8, votedByMe: false, createdAt: now, likes: 2, likedByMe: false, comments: 0 },
  ]],
  [/\/api\/memories\/years/, [2026, 2019, 2003, 1987, 1965]],
  [/\/api\/memories\/games/, [
    { id: 'g1', imageId: '', hint: 'صورة من ١٩٧٤', guessCount: 3, answer: null, revealed: false, mine: false },
  ]],
  [/\/api\/memories\/stories/, [
    { id: 's1', weekKey: '2026-W52', title: 'حكاية بيت الجد', speakerName: 'سعاد عبد الحفيظ', audioId: '', durationSeconds: 420 },
  ]],
  [/\/api\/memories/, [
    { id: 'mm1', year: 1987, month: 4, day: 12, title: 'أول لمّة في بيت الجد', body: 'الصورة دي كانت في درج المطبخ عند عمتي ٣٠ سنة.', createdByName: 'محمود عبد الحفيظ', imageIds: ['img-a', 'img-b', 'img-c'], videoIds: ['vid-1'], createdAt: now, likes: 7, likedByMe: false, comments: 2 },
    { id: 'mm2', year: 2026, month: null, day: null, title: 'لمّة رمضان', body: '', createdByName: 'هدى', imageIds: [], videoIds: [], createdAt: now, likes: 0, likedByMe: false, comments: 0 },
    { id: 'mm3', year: 2004, month: 1, day: null, title: 'عيد في البلد', body: '', createdByName: 'سعاد عبد الحفيظ', imageIds: ['img-b'], videoIds: [], createdAt: now, likes: 4, likedByMe: true, comments: 1 },
    { id: 'mm4', year: 1998, month: 6, day: 29, title: 'يوم ما اتولدت', body: '', createdByName: 'محمود عبد الحفيظ', imageIds: ['img-c', 'img-a'], videoIds: [], createdAt: now, likes: 9, likedByMe: false, comments: 3 },
    { id: 'mm5', year: 2019, month: 8, day: null, title: 'فرح مريم', body: '', createdByName: 'كريم', imageIds: ['img-a'], videoIds: [], createdAt: now, likes: 5, likedByMe: false, comments: 0 },
  ]],
  [/\/api\/chat/, [
    { id: 'c1', authorId: 'm1', authorName: 'محمود عبد الحفيظ', body: 'العزومة الجمعة بعد المغرب. اللي جاي يقول عشان نعرف العدد.', createdAt: now, replyToId: null, replyPreview: null, reactions: ['👍', '❤️'], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
    { id: 'c2', authorId: 'm2', authorName: 'هدى', body: 'أنا جاية، وهجيب معايا الحلو.', createdAt: now, replyToId: 'c1', replyPreview: 'العزومة الجمعة بعد المغرب', reactions: ['❤️'], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
    { id: 'c3', authorId: 'demo', authorName: 'أمين العيلة', body: 'تمام، أنا معايا الكاميرا وهصوّر اللمة وأحطها في الذكريات.', createdAt: now, replyToId: null, replyPreview: null, reactions: ['👍'], deleted: false, deletedByAdmin: false, canDelete: true, deleteDeadline: now },
    { id: 'c4', authorId: 'm3', authorName: 'كريم', body: 'وأنا هجيب الطربيزة والكراسي.', createdAt: now, replyToId: null, replyPreview: null, reactions: [], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
    { id: 'c5', authorId: 'm4', authorName: 'سعاد عبد الحفيظ', body: 'ربنا يخليكم. أنا مش هقدر أجي، بس ابعتوا ليا الصور.', createdAt: now, replyToId: 'c1', replyPreview: 'اللي جاي يقول عشان نعرف العدد', reactions: ['❤️'], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
    { id: 'c6', authorId: 'm5', authorName: 'يوسف', body: 'هعدي على تيتة وأجيبها معايا.', createdAt: now, replyToId: null, replyPreview: null, reactions: ['👍', '❤️'], deleted: false, deletedByAdmin: false, canDelete: false, deleteDeadline: null },
  ]],
  [/\/api\/calendar\/upcoming/, {
    events: [{ id: 'e1', title: 'لمّة الشهر', startsAt: now, place: 'بيت محمود عبد الحفيظ', kind: 'Gathering', createdByName: 'محمود عبد الحفيظ', yes: 14, no: 2, maybe: 3, headcount: 17, myAnswer: null, cancelled: false }],
    birthdays: [{ memberId: 'm4', name: 'سعاد عبد الحفيظ', birthDate: '1950-01-03', turning: 77 }],
  }],
  [/\/api\/calendar/, [{ id: 'e1', title: 'لمّة الشهر', startsAt: now, place: 'بيت محمود عبد الحفيظ', kind: 'Gathering', createdByName: 'محمود عبد الحفيظ', yes: 14, no: 2, maybe: 3, headcount: 17, myAnswer: 'Yes', cancelled: false }]],
  [/\/api\/directory\/numbers/, [
    { memberId: 'm1', name: 'محمود عبد الحفيظ', phone: '01000000001', branch: 'فرع محمود', optedIn: true },
    { memberId: 'm2', name: 'هدى', phone: null, branch: 'فرع محمود', optedIn: false },
  ]],
  [/\/api\/directory\/trust/, [
    { id: 't1', category: 'Doctor', name: 'د. سامي عبد الله', area: 'المهندسين', phone: null, note: 'جرّبناه في العيلة كلها', usedByName: 'هدى', createdAt: now },
  ]],
  [/\/api\/directory\/map/, [{ memberId: 'm1', name: 'محمود عبد الحفيظ', city: 'الجيزة', branch: 'فرع محمود' }, { memberId: 'm4', name: 'سعاد عبد الحفيظ', city: 'الإسكندرية', branch: 'فرع نادية' }]],
  [/\/api\/market/, [
    { id: 'k1', title: 'طربيزة سفرة خشب', description: '٦ كراسي، حالة كويسة', price: 2500, lendOnly: false, imageId: null, ownerName: 'كريم', ownerId: 'm5', status: 'Open', createdAt: now, mine: false },
  ]],
  [/\/api\/tree\/suggestions/, []],
  [/\/api\/tree/, people],
];

export function installMockApi() {
  const original = window.fetch;

  window.fetch = async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = typeof input === 'string' ? input : input instanceof URL ? input.toString() : input.url;
    if (!url.includes('/api/')) return original(input, init);

    // An upload in the demo just gets an id back; the bytes never leave the page.
    if (/\/api\/images$/.test(url) && (init?.method ?? 'GET').toUpperCase() === 'POST') {
      return json({ id: `img-upload-${Date.now()}`, width: 1600, height: 1200 });
    }

    // A video upload in the demo gets an id back; the bytes never leave the page.
    if (/\/api\/videos$/.test(url) && (init?.method ?? 'GET').toUpperCase() === 'POST') {
      return json({ id: `vid-upload-${Date.now()}`, bytes: 1024 });
    }

    // The player asks for an address; in the demo it points at the family film the build ships.
    if (/\/api\/videos\/[0-9a-z-]+\/ticket$/.test(url)) {
      return json({ url: `${window.location.origin}/media/family.mp4`, expiresAt: now });
    }

    // Adding videos to a memory, under the same rule as the photos.
    const memoryVideos = url.match(/\/api\/memories\/([0-9a-z-]+)\/videos$/);
    if (memoryVideos && (init?.method ?? 'GET').toUpperCase() === 'POST') {
      const body = JSON.parse(String(init?.body ?? '{}')) as { videoIds?: string[] };
      const row = memoryRows.find((memory) => memory.id === memoryVideos[1]);
      if (!row) return new Response(JSON.stringify({ title: 'memory.not_found' }), { status: 404, headers: { 'Content-Type': 'application/json' } });
      for (const id of body.videoIds ?? []) if (!row.videoIds.includes(id)) row.videoIds.push(id);
      return json(true);
    }

    // Editing a memory in the demo: the shelf really changes, so the screen can be judged.
    const memoryEdit = url.match(/\/api\/memories\/([0-9a-z-]+)$/);
    if (memoryEdit && (init?.method ?? 'GET').toUpperCase() === 'PUT') {
      const body = JSON.parse(String(init?.body ?? '{}')) as {
        year?: number; month?: number | null; day?: number | null; title?: string; body?: string;
        imageIds?: string[]; videoIds?: string[]; coverImageId?: string | null;
      };
      const row = memoryRows.find((memory) => memory.id === memoryEdit[1]);
      if (!row) return new Response(JSON.stringify({ title: 'memory.not_found' }), { status: 404, headers: { 'Content-Type': 'application/json' } });

      if (typeof body.year === 'number') row.year = body.year;
      if (body.month !== undefined) row.month = body.month ?? null;
      if (body.day !== undefined) row.day = body.day ?? null;
      if (typeof body.title === 'string') row.title = body.title;
      if (typeof body.body === 'string') row.body = body.body;
      if (Array.isArray(body.imageIds)) row.imageIds = body.imageIds;
      if (Array.isArray(body.videoIds)) row.videoIds = body.videoIds;
      row.coverImageId = body.coverImageId && row.imageIds.includes(body.coverImageId)
        ? body.coverImageId
        : (row.imageIds[0] ?? null);
      return json(true);
    }

    // The admin dashboard: the door, the room, and the two buttons that move someone between them.
    if (/\/api\/admin\/members\/pending$/.test(url)) {
      return json(pendingRows.map(({ hasContent, ...row }) => { void hasContent; return row; }));
    }

    if (/\/api\/admin\/members$/.test(url)) return json(activeRows);

    const adminAction = url.match(/\/api\/admin\/members\/([0-9a-z-]+)\/(activate|reject|deactivate)$/);
    if (adminAction && (init?.method ?? 'GET').toUpperCase() === 'POST') {
      const [, id, action] = adminAction;
      const index = pendingRows.findIndex((row) => row.id === id);
      if (action === 'activate' && index >= 0) {
        const [row] = pendingRows.splice(index, 1);
        activeRows.push({ id: row.id, fullName: row.fullName, email: row.email, role: 'Member', createdAt: row.createdAt, activatedAt: new Date().toISOString() });
        return json({ id: row.id, fullName: row.fullName, email: row.email });
      }
      if (action === 'reject' && index >= 0) {
        if (pendingRows[index].hasContent) return json({ removed: false, deactivated: true });
        pendingRows.splice(index, 1);
        return json({ removed: true, deactivated: false });
      }
      if (action === 'deactivate') {
        const at = activeRows.findIndex((row) => row.id === id);
        if (at >= 0 && activeRows[at].role !== 'Admin') activeRows.splice(at, 1);
        return json(true);
      }
      return json(null);
    }

    // A birthday set from the calendar lands on the member, and the upcoming list follows it.
    const birthday = url.match(/\/api\/members\/([0-9a-z-]+)\/birthday$/);
    if (birthday && (init?.method ?? 'GET').toUpperCase() === 'PUT') {
      const body = JSON.parse(String(init?.body ?? '{}')) as { birthDate?: string };
      const member = demoMembers.find((row) => row.id === birthday[1]);
      if (!member) return new Response(JSON.stringify({ title: 'member.not_found' }), { status: 404, headers: { 'Content-Type': 'application/json' } });
      member.birthDate = body.birthDate ?? null;
      return json(member.birthDate);
    }

    if (/\/api\/calendar\/upcoming$/.test(url)) {
      const today = new Date(now);
      const birthdays = demoMembers
        .filter((member) => member.birthDate)
        .map((member) => {
          const [y, m, d] = member.birthDate!.split('-').map(Number);
          const next = new Date(today.getFullYear(), m - 1, d);
          return { memberId: member.id, name: member.name, birthDate: member.birthDate!, turning: next.getFullYear() - y, at: next.getTime() };
        })
        .sort((a, b) => a.at - b.at)
        .slice(0, 5)
        .map(({ at, ...rest }) => { void at; return rest; });
      return json({
        events: [{ id: 'e1', title: 'لمّة الشهر', startsAt: now, place: 'بيت محمود عبد الحفيظ', kind: 'Gathering', createdByName: 'محمود عبد الحفيظ', yes: 14, no: 2, maybe: 3, headcount: 17, myAnswer: null, cancelled: false }],
        birthdays,
      });
    }

    // The shelf's own archive: how many memories and photos sit under each year.
    if (/\/api\/memories\/archive$/.test(url)) {
      const byYear = new Map<number, { year: number; count: number; photos: number }>();
      for (const memory of memoryRows) {
        const row = byYear.get(memory.year) ?? { year: memory.year, count: 0, photos: 0 };
        row.count += 1;
        row.photos += memory.imageIds.length;
        byYear.set(memory.year, row);
      }
      return json([...byYear.values()].sort((a, b) => b.year - a.year));
    }

    // The years a section really holds here. The demo's posts, dishes and its one event are
    // all dated today, so those sections hold this year alone.
    const sectionYears = url.match(/\/api\/sections\/([a-z]+)\/years$/);
    if (sectionYears) {
      const today = new Date(now).getFullYear();
      const rows: number[] = {
        memories: memoryRows.map((memory) => memory.year),
        feed: [today],
        kitchen: [today],
        calendar: [today],
      }[sectionYears[1]] ?? [];
      return json({ years: Array.from(new Set(rows)).sort((a, b) => b - a) });
    }

    // The shelf obeys the same date rules as the real one: a memory that only knows its year
    // stays under that year and never shows up under a month or a day.
    if (/\/api\/memories(\?|$)/.test(url) && (init?.method ?? 'GET').toUpperCase() === 'GET') {
      const params = new URL(url, window.location.origin).searchParams;
      const pick = (name: string) => (params.get(name) ? Number(params.get(name)) : null);
      const [year, month, day] = [pick('year'), pick('month'), pick('day')];
      return json(memoryRows
        .filter((memory) => year === null || memory.year === year)
        .filter((memory) => month === null || memory.month === month)
        .filter((memory) => day === null || memory.day === day));
    }

    // A new memory in the demo really lands on the shelf, so an old year can be judged too.
    if (/\/api\/memories$/.test(url) && (init?.method ?? 'GET').toUpperCase() === 'POST') {
      const body = JSON.parse(String(init?.body ?? '{}')) as {
        year?: number; month?: number | null; day?: number | null; title?: string; body?: string;
        imageIds?: string[]; videoIds?: string[];
      };
      const id = `mm-new-${Date.now()}`;
      memoryRows.unshift({
        id, year: Number(body.year), month: body.month ?? null, day: body.day ?? null,
        title: body.title ?? '', body: body.body ?? '', createdByName: 'أمين العيلة',
        imageIds: body.imageIds ?? [], videoIds: body.videoIds ?? [], createdAt: new Date().toISOString(),
        likes: 0, likedByMe: false, comments: 0, mine: true,
        coverImageId: (body.imageIds ?? [])[0] ?? null,
      });
      return json(id);
    }

    // Faces for the demo tree, painted instead of fetched from an image store.
    const image = url.match(/\/api\/images\/([^?]+)/);
    if (image) {
      const blob = await portrait(image[1]);
      return new Response(blob, { status: 200, headers: { 'Content-Type': 'image/jpeg' } });
    }

    if (/\/api\/tree\/import$/.test(url)) {
      const body = init?.body ? JSON.parse(String(init.body)) as { people?: unknown[]; dryRun?: boolean } : {};
      const lines = body.people ?? [];
      return json({
        dryRun: Boolean(body.dryRun), created: lines.length, updated: 0, unchanged: 0,
        people: lines.map((line, index) => {
          const row = line as { key?: string; fullName?: string };
          return { key: row.key ?? null, id: `demo-${index}`, fullName: row.fullName ?? '', action: 'created' };
        }),
      });
    }

    const person = url.match(/\/api\/tree\/([^/?]+)$/);
    if (person && person[1] !== 'suggestions' && person[1] !== 'import') {
      const found = people.find((candidate) => candidate.id === person[1]);
      if (!found) return new Response(JSON.stringify(null), { status: 404, headers: { 'Content-Type': 'application/json' } });
      return json({
        person: found,
        children: people.filter((candidate) => candidate.parentPersonId === found.id),
        siblings: people.filter((candidate) => candidate.parentPersonId === found.parentPersonId && candidate.id !== found.id),
        photoCount: found.photoImageId ? 1 : 0,
        memoryCount: 0,
      });
    }

    const match = routes.find(([pattern]) => pattern.test(url));
    return json(match ? match[1] : null);
  };
}

function json(body: unknown) {
  return new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } });
}

/** A warm studio portrait: light wall, dark sweater, a face that still reads at 40px. */
async function portrait(seed: string): Promise<Blob> {
  const canvas = document.createElement('canvas');
  canvas.width = 240;
  canvas.height = 240;
  const ctx = canvas.getContext('2d')!;
  const hue = 20 + (hash(seed) % 30);

  const wall = ctx.createLinearGradient(0, 0, 240, 240);
  wall.addColorStop(0, `hsl(${hue} 34% 90%)`);
  wall.addColorStop(1, `hsl(${hue} 26% 72%)`);
  ctx.fillStyle = wall;
  ctx.fillRect(0, 0, 240, 240);

  // Sweater.
  ctx.fillStyle = `hsl(${hue + 190} 16% 30%)`;
  ctx.beginPath();
  ctx.ellipse(120, 268, 112, 96, 0, Math.PI, 0);
  ctx.fill();

  // Neck, then head.
  ctx.fillStyle = `hsl(28 42% 68%)`;
  ctx.fillRect(100, 150, 40, 44);
  ctx.beginPath();
  ctx.ellipse(120, 118, 54, 64, 0, 0, Math.PI * 2);
  ctx.fill();

  // Hair.
  ctx.fillStyle = `hsl(${hue + 12} 24% 22%)`;
  ctx.beginPath();
  ctx.ellipse(120, 74, 57, 42, 0, Math.PI, 0);
  ctx.fill();

  // Cheeks and a chin shadow, so the face has a light direction.
  const light = ctx.createRadialGradient(96, 96, 6, 120, 118, 90);
  light.addColorStop(0, 'rgba(255,246,232,0.5)');
  light.addColorStop(1, 'rgba(255,246,232,0)');
  ctx.fillStyle = light;
  ctx.beginPath();
  ctx.ellipse(120, 118, 54, 64, 0, 0, Math.PI * 2);
  ctx.fill();

  const vignette = ctx.createRadialGradient(120, 110, 70, 120, 120, 200);
  vignette.addColorStop(0, 'rgba(0,0,0,0)');
  vignette.addColorStop(1, 'rgba(70,45,20,0.16)');
  ctx.fillStyle = vignette;
  ctx.fillRect(0, 0, 240, 240);

  return await new Promise<Blob>((resolve) => canvas.toBlob((blob) => resolve(blob!), 'image/jpeg', 0.92));
}

function hash(text: string): number {
  let value = 0;
  for (let index = 0; index < text.length; index += 1) value = (value * 31 + text.charCodeAt(index)) % 100003;
  return value;
}
