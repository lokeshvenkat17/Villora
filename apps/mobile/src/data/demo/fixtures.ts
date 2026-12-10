import type { Lang } from '../../i18n/languages';
import type { LocalizedText } from '../../i18n/localized';
import type {
  AnnouncementCategory,
  AnnouncementPriority,
  DirectoryCategory,
  PostCategory,
} from '../types';

/**
 * RAW DEMO FIXTURES. Everything here is fictional: village names, people, organizations and events.
 * Dates are offsets from "today" (India time) so the demo always looks current. There are no real
 * people, phone numbers, addresses or links, by design. Text may contain `{date:+N}` tokens.
 */

export type RawVillage = {
  id: string;
  name: LocalizedText;
  subdistrict: LocalizedText;
  district: LocalizedText;
  state: LocalizedText;
  description: LocalizedText;
};

export type RawPost = {
  id: string;
  villageId: string;
  authorName: string;
  category: PostCategory;
  language: Lang;
  body: string;
  daysAgo: number;
  time: string;
  helpful: number;
  comments: number;
};

export type RawAnnouncement = {
  id: string;
  villageId: string;
  category: AnnouncementCategory;
  priority: AnnouncementPriority;
  issuer: LocalizedText;
  title: LocalizedText;
  body: LocalizedText;
  publishedDay: number;
  publishedTime: string;
  validUntilDay?: number;
  validUntilTime?: string;
  correction?: { day: number; time: string; reason: LocalizedText };
};

export type RawEvent = {
  id: string;
  villageId: string;
  title: LocalizedText;
  description: LocalizedText;
  venue: LocalizedText;
  organizer: LocalizedText;
  startDay: number;
  startTime: string;
  durationMinutes: number;
  accessibilityNote?: LocalizedText;
  listedDay: number;
  going: number;
  interested: number;
};

export type RawDirectoryEntry = {
  id: string;
  villageId: string;
  category: DirectoryCategory;
  name: LocalizedText;
  where: LocalizedText;
  hours: LocalizedText;
  services: LocalizedText;
  reviewedDay: number;
};

export const VILLAGES: RawVillage[] = [
  {
    id: 'chintalapadu',
    name: { en: 'Chintalapadu', te: 'చింతలపాడు' },
    subdistrict: { en: 'Ramannapeta Mandal', te: 'రామన్నపేట మండలం' },
    district: { en: 'Sample District', te: 'నమూనా జిల్లా' },
    state: { en: 'Sample State', te: 'నమూనా రాష్ట్రం' },
    description: {
      en: 'A farming village with a weekly market and a lake at its edge.',
      te: 'వారపు సంత, ఊరి అంచున చెరువు ఉన్న వ్యవసాయ గ్రామం.',
    },
  },
  {
    id: 'sundarapuram',
    name: { en: 'Sundarapuram', te: 'సుందరపురం' },
    subdistrict: { en: 'Veerapalem Mandal', te: 'వీరపాలెం మండలం' },
    district: { en: 'Sample District', te: 'నమూనా జిల్లా' },
    state: { en: 'Sample State', te: 'నమూనా రాష్ట్రం' },
    description: {
      en: 'A village by the river, known for its library and temple tank.',
      te: 'నది ఒడ్డున ఉన్న గ్రామం, గ్రంథాలయం, గుడి కోనేరుకు పేరు.',
    },
  },
];

export const POSTS: RawPost[] = [
  {
    id: 'post-c1',
    villageId: 'chintalapadu',
    authorName: 'Lakshmi D.',
    category: 'discussion',
    language: 'te',
    body: 'చెరువు గట్టు మరమ్మత్తు పనులకు ఈ శనివారం ఉదయం 7 గంటలకు ఎవరైనా సహాయం చేయగలరా? పంచాయతీ కార్యాలయం దగ్గర కలుద్దాం.',
    daysAgo: 0,
    time: '08:10',
    helpful: 14,
    comments: 6,
  },
  {
    id: 'post-c2',
    villageId: 'chintalapadu',
    authorName: 'Ravi K.',
    category: 'update',
    language: 'en',
    body: 'The new water filter at the primary school is working. Thank you to everyone who gave their time last month.',
    daysAgo: 1,
    time: '18:20',
    helpful: 31,
    comments: 4,
  },
  {
    id: 'post-c3',
    villageId: 'chintalapadu',
    authorName: 'Suresh P.',
    category: 'farming',
    language: 'en',
    body: 'Has anyone tried a short-duration paddy variety this season? Happy to share what worked on my plot.',
    daysAgo: 2,
    time: '07:45',
    helpful: 9,
    comments: 11,
  },
  {
    id: 'post-c4',
    villageId: 'chintalapadu',
    authorName: 'Padma S.',
    category: 'culture',
    language: 'te',
    body: 'సంక్రాంతికి ముగ్గుల పోటీ పెడదామా? ఆసక్తి ఉన్నవారు వ్యాఖ్యలో తెలియజేయండి.',
    daysAgo: 3,
    time: '19:05',
    helpful: 22,
    comments: 9,
  },
  {
    id: 'post-c5',
    villageId: 'chintalapadu',
    authorName: 'Anil M.',
    category: 'question',
    language: 'en',
    body: 'Does anyone know the Monday bus timing from the junction to the mandal office?',
    daysAgo: 4,
    time: '11:30',
    helpful: 3,
    comments: 5,
  },
  {
    id: 'post-s1',
    villageId: 'sundarapuram',
    authorName: 'Kavitha R.',
    category: 'update',
    language: 'en',
    body: 'Street light repair on the main road was completed yesterday. Please tell us if any are still dark.',
    daysAgo: 0,
    time: '09:00',
    helpful: 18,
    comments: 3,
  },
  {
    id: 'post-s2',
    villageId: 'sundarapuram',
    authorName: 'Venkat N.',
    category: 'discussion',
    language: 'te',
    body: 'మన గ్రంథాలయంలో పిల్లల కోసం ఆదివారం కథల సమయం పెడితే ఎలా ఉంటుంది?',
    daysAgo: 1,
    time: '17:40',
    helpful: 27,
    comments: 8,
  },
  {
    id: 'post-s3',
    villageId: 'sundarapuram',
    authorName: 'Mohan T.',
    category: 'farming',
    language: 'en',
    body: 'We built a simple drip irrigation set for the vegetable plot. Happy to show it to anyone interested.',
    daysAgo: 2,
    time: '06:50',
    helpful: 12,
    comments: 7,
  },
  {
    id: 'post-s4',
    villageId: 'sundarapuram',
    authorName: 'Sarala B.',
    category: 'discussion',
    language: 'te',
    body: 'బస్ స్టాప్ దగ్గర నీడ కోసం షెడ్ అవసరం. గ్రామ సభలో ఈ విషయం ప్రస్తావిద్దాం.',
    daysAgo: 3,
    time: '12:15',
    helpful: 19,
    comments: 10,
  },
  {
    id: 'post-s5',
    villageId: 'sundarapuram',
    authorName: 'Gopi L.',
    category: 'thanks',
    language: 'en',
    body: 'Thank you to the volunteers who cleaned the temple tank on Sunday.',
    daysAgo: 5,
    time: '10:00',
    helpful: 40,
    comments: 6,
  },
];

export const ANNOUNCEMENTS: RawAnnouncement[] = [
  {
    id: 'ann-c1',
    villageId: 'chintalapadu',
    category: 'water',
    priority: 'important',
    issuer: { en: 'Gram Panchayat (Demo)', te: 'గ్రామ పంచాయతీ (డెమో)' },
    title: {
      en: 'Drinking water supply paused on {date:+2}',
      te: '{date:+2} న తాగునీటి సరఫరా నిలిపివేత',
    },
    body: {
      en: 'The overhead tank will be cleaned on {date:+2}. Water supply will be paused from 9 am to 2 pm. Please store drinking water in advance.',
      te: '{date:+2} న ఓవర్‌హెడ్ ట్యాంక్ శుభ్రం చేస్తారు. ఉదయం 9 నుండి మధ్యాహ్నం 2 వరకు నీటి సరఫరా ఉండదు. దయచేసి ముందుగానే తాగునీరు నిల్వ చేసుకోండి.',
    },
    publishedDay: -1,
    publishedTime: '16:00',
    validUntilDay: 2,
    validUntilTime: '14:00',
    correction: {
      day: 0,
      time: '08:00',
      reason: {
        en: 'The pause time was corrected from 10 am to 3 pm, to 9 am to 2 pm.',
        te: 'నిలిపివేత సమయాన్ని ఉదయం 10 – మధ్యాహ్నం 3 నుండి ఉదయం 9 – మధ్యాహ్నం 2 కు సరిదిద్దాము.',
      },
    },
  },
  {
    id: 'ann-c2',
    villageId: 'chintalapadu',
    category: 'health',
    priority: 'important',
    issuer: { en: 'Primary Health Centre (Demo)', te: 'ప్రాథమిక ఆరోగ్య కేంద్రం (డెమో)' },
    title: { en: 'Free health camp on {date:+5}', te: '{date:+5} న ఉచిత ఆరోగ్య శిబిరం' },
    body: {
      en: 'Blood pressure and blood sugar checks, and basic advice from a visiting doctor, from 10 am to 2 pm at the Primary Health Centre. Please bring any earlier health records.',
      te: 'ప్రాథమిక ఆరోగ్య కేంద్రంలో ఉదయం 10 నుండి మధ్యాహ్నం 2 వరకు రక్తపోటు, రక్తంలో చక్కెర పరీక్షలు, వచ్చే వైద్యుల సలహా ఉంటుంది. మీ పాత ఆరోగ్య రికార్డులు ఉంటే తీసుకురండి.',
    },
    publishedDay: -2,
    publishedTime: '11:00',
    validUntilDay: 5,
    validUntilTime: '14:00',
  },
  {
    id: 'ann-c3',
    villageId: 'chintalapadu',
    category: 'education',
    priority: 'general',
    issuer: { en: 'Government Primary School (Demo)', te: 'ప్రభుత్వ ప్రాథమిక పాఠశాల (డెమో)' },
    title: {
      en: 'Admissions open for the next school year',
      te: 'వచ్చే విద్యా సంవత్సర ప్రవేశాలు ప్రారంభం',
    },
    body: {
      en: 'Admissions for Class 1 are open at the school office on working days from 10 am to 4 pm.',
      te: 'ఒకటో తరగతి ప్రవేశాలు పని దినాల్లో ఉదయం 10 నుండి సాయంత్రం 4 వరకు పాఠశాల కార్యాలయంలో జరుగుతున్నాయి.',
    },
    publishedDay: -4,
    publishedTime: '10:00',
    validUntilDay: 30,
    validUntilTime: '16:00',
  },
  {
    id: 'ann-c4',
    villageId: 'chintalapadu',
    category: 'panchayat',
    priority: 'general',
    issuer: { en: 'Gram Panchayat (Demo)', te: 'గ్రామ పంచాయతీ (డెమో)' },
    title: { en: 'Gram Sabha agenda published', te: 'గ్రామ సభ అజెండా ప్రకటన' },
    body: {
      en: 'The agenda for the next Gram Sabha includes the drinking water schedule, road repairs and the school kitchen shed. Residents may read the full agenda at the Panchayat office.',
      te: 'తదుపరి గ్రామ సభ అజెండాలో తాగునీటి షెడ్యూల్, రోడ్ల మరమ్మత్తులు, పాఠశాల వంట షెడ్ ఉన్నాయి. పూర్తి అజెండాను పంచాయతీ కార్యాలయంలో చదవవచ్చు.',
    },
    publishedDay: -3,
    publishedTime: '12:00',
    validUntilDay: 3,
    validUntilTime: '12:00',
  },
  {
    // English only on purpose: shows the "not available in your language" fallback for Telugu readers.
    id: 'ann-c5',
    villageId: 'chintalapadu',
    category: 'agriculture',
    priority: 'general',
    issuer: { en: 'Cooperative Society (Demo)' },
    title: { en: 'Seed distribution at the cooperative society' },
    body: {
      en: 'Certified seed will be distributed to registered members from 9 am. Please carry your membership card.',
    },
    publishedDay: -5,
    publishedTime: '09:00',
    validUntilDay: 10,
    validUntilTime: '13:00',
  },
  {
    id: 'ann-s1',
    villageId: 'sundarapuram',
    category: 'transport',
    priority: 'important',
    issuer: { en: 'Transport Office (Demo)', te: 'రవాణా కార్యాలయం (డెమో)' },
    title: {
      en: 'Bus route changed during road repair',
      te: 'రోడ్డు మరమ్మత్తు సమయంలో బస్సు మార్గం మార్పు',
    },
    body: {
      en: 'Until the repair is finished, buses will use the old bridge road and will not stop at the main bus stop. Please board at the temple junction.',
      te: 'మరమ్మత్తు పూర్తయ్యే వరకు బస్సులు పాత వంతెన రోడ్డు గుండా వెళ్తాయి, ప్రధాన బస్ స్టాప్ వద్ద ఆగవు. దయచేసి గుడి జంక్షన్ వద్ద ఎక్కండి.',
    },
    publishedDay: -1,
    publishedTime: '08:30',
    validUntilDay: 12,
    validUntilTime: '20:00',
  },
  {
    id: 'ann-s2',
    villageId: 'sundarapuram',
    category: 'agriculture',
    priority: 'general',
    issuer: { en: 'Agriculture Office (Demo)', te: 'వ్యవసాయ కార్యాలయం (డెమో)' },
    title: { en: 'Soil testing camp for farmers', te: 'రైతుల కోసం మట్టి పరీక్ష శిబిరం' },
    body: {
      en: 'Bring a small soil sample from your field in a clean bag on {date:+7}. Results are explained on the spot.',
      te: '{date:+7} న మీ పొలం నుండి చిన్న మట్టి నమూనాను శుభ్రమైన సంచిలో తీసుకురండి. ఫలితాలను అక్కడే వివరిస్తారు.',
    },
    publishedDay: -2,
    publishedTime: '10:00',
    validUntilDay: 7,
    validUntilTime: '13:00',
  },
  {
    id: 'ann-s3',
    villageId: 'sundarapuram',
    category: 'panchayat',
    priority: 'general',
    issuer: { en: 'Gram Panchayat (Demo)', te: 'గ్రామ పంచాయతీ (డెమో)' },
    title: { en: 'Ward member office hours updated', te: 'వార్డు సభ్యుల కార్యాలయ సమయాలు మార్పు' },
    body: {
      en: 'The ward member will now be available at the Panchayat office every Tuesday and Friday from 4 pm to 6 pm.',
      te: 'వార్డు సభ్యులు ఇకపై ప్రతి మంగళవారం, శుక్రవారం సాయంత్రం 4 నుండి 6 వరకు పంచాయతీ కార్యాలయంలో అందుబాటులో ఉంటారు.',
    },
    publishedDay: -6,
    publishedTime: '15:00',
  },
];

export const EVENTS: RawEvent[] = [
  {
    id: 'evt-c1',
    villageId: 'chintalapadu',
    title: { en: 'Gram Sabha meeting', te: 'గ్రామ సభ సమావేశం' },
    description: {
      en: 'Residents discuss the drinking water schedule, road repairs and the school kitchen shed. Everyone is welcome to listen and speak.',
      te: 'తాగునీటి షెడ్యూల్, రోడ్ల మరమ్మత్తులు, పాఠశాల వంట షెడ్ గురించి గ్రామస్తులు చర్చిస్తారు. వినడానికి, మాట్లాడటానికి అందరికీ స్వాగతం.',
    },
    venue: { en: 'Panchayat office hall', te: 'పంచాయతీ కార్యాలయ హాలు' },
    organizer: { en: 'Gram Panchayat (Demo)', te: 'గ్రామ పంచాయతీ (డెమో)' },
    startDay: 3,
    startTime: '10:30',
    durationMinutes: 120,
    accessibilityNote: {
      en: 'Ground-floor hall with seating. Ramp at the entrance.',
      te: 'కింది అంతస్తులో హాలు, కూర్చునే ఏర్పాటు ఉంది. ప్రవేశం వద్ద ర్యాంప్ ఉంది.',
    },
    listedDay: -2,
    going: 48,
    interested: 12,
  },
  {
    id: 'evt-c2',
    villageId: 'chintalapadu',
    title: { en: 'Free health camp', te: 'ఉచిత ఆరోగ్య శిబిరం' },
    description: {
      en: 'Blood pressure and sugar checks and basic advice from a visiting doctor.',
      te: 'రక్తపోటు, చక్కెర పరీక్షలు, వచ్చే వైద్యుల సలహా.',
    },
    venue: { en: 'Primary Health Centre', te: 'ప్రాథమిక ఆరోగ్య కేంద్రం' },
    organizer: { en: 'Primary Health Centre (Demo)', te: 'ప్రాథమిక ఆరోగ్య కేంద్రం (డెమో)' },
    startDay: 5,
    startTime: '10:00',
    durationMinutes: 240,
    accessibilityNote: {
      en: 'Wheelchair access and seating available.',
      te: 'వీల్‌చైర్ ప్రవేశం, కూర్చునే ఏర్పాటు ఉన్నాయి.',
    },
    listedDay: -2,
    going: 63,
    interested: 20,
  },
  {
    id: 'evt-c3',
    villageId: 'chintalapadu',
    title: { en: 'Sankranti rangoli competition', te: 'సంక్రాంతి ముగ్గుల పోటీ' },
    description: {
      en: 'Families draw rangoli designs in front of the school. Prizes are small and symbolic. Come with colours and good spirit.',
      te: 'కుటుంబాలు పాఠశాల ముందు ముగ్గులు వేస్తారు. బహుమతులు చిన్నవి, గుర్తుగా ఇచ్చేవి. రంగులతో, ఉత్సాహంతో రండి.',
    },
    venue: { en: 'School ground', te: 'పాఠశాల మైదానం' },
    organizer: { en: 'Youth Club (Demo)', te: 'యువజన సంఘం (డెమో)' },
    startDay: 20,
    startTime: '16:00',
    durationMinutes: 150,
    listedDay: -6,
    going: 25,
    interested: 31,
  },
  {
    id: 'evt-s1',
    villageId: 'sundarapuram',
    title: { en: "Children's story hour", te: 'పిల్లల కథల సమయం' },
    description: {
      en: 'Volunteers read folk stories in Telugu and English for children aged 5 to 10.',
      te: 'స్వచ్ఛంద కార్యకర్తలు 5 నుండి 10 ఏళ్ల పిల్లలకు తెలుగు, ఆంగ్లంలో జానపద కథలు చదివి వినిపిస్తారు.',
    },
    venue: { en: 'Village library', te: 'గ్రామ గ్రంథాలయం' },
    organizer: { en: 'Library Committee (Demo)', te: 'గ్రంథాలయ కమిటీ (డెమో)' },
    startDay: 4,
    startTime: '17:00',
    durationMinutes: 90,
    accessibilityNote: {
      en: 'Floor seating with mats. Chairs available on request.',
      te: 'చాపలపై నేల మీద కూర్చునే ఏర్పాటు. కావాలంటే కుర్చీలు ఇస్తారు.',
    },
    listedDay: -1,
    going: 18,
    interested: 9,
  },
  {
    id: 'evt-s2',
    villageId: 'sundarapuram',
    title: { en: 'Soil testing camp', te: 'మట్టి పరీక్ష శిబిరం' },
    description: {
      en: 'Agriculture officers test soil samples and explain the results.',
      te: 'వ్యవసాయ అధికారులు మట్టి నమూనాలను పరీక్షించి ఫలితాలను వివరిస్తారు.',
    },
    venue: { en: 'Cooperative society yard', te: 'సహకార సంఘం ఆవరణ' },
    organizer: { en: 'Agriculture Office (Demo)', te: 'వ్యవసాయ కార్యాలయం (డెమో)' },
    startDay: 7,
    startTime: '09:30',
    durationMinutes: 240,
    listedDay: -2,
    going: 34,
    interested: 15,
  },
  {
    id: 'evt-s3',
    villageId: 'sundarapuram',
    title: { en: 'Temple tank volunteer drive', te: 'గుడి కోనేరు శుభ్రత శ్రమదానం' },
    description: {
      en: 'Volunteers clean the temple tank steps and surroundings. Gloves and bags are provided.',
      te: 'స్వచ్ఛంద కార్యకర్తలు గుడి కోనేరు మెట్లు, పరిసరాలు శుభ్రం చేస్తారు. చేతి తొడుగులు, సంచులు ఇస్తారు.',
    },
    venue: { en: 'Temple tank', te: 'గుడి కోనేరు' },
    organizer: { en: 'Village Youth Group (Demo)', te: 'గ్రామ యువజన బృందం (డెమో)' },
    startDay: 9,
    startTime: '07:00',
    durationMinutes: 180,
    accessibilityNote: {
      en: 'Steps are uneven. Light tasks are available for those who cannot climb.',
      te: 'మెట్లు సమానంగా ఉండవు. ఎక్కలేనివారికి తేలికపాటి పనులు ఉన్నాయి.',
    },
    listedDay: -3,
    going: 22,
    interested: 11,
  },
];

export const DIRECTORY: RawDirectoryEntry[] = [
  {
    id: 'dir-c1',
    villageId: 'chintalapadu',
    category: 'panchayat',
    name: { en: 'Gram Panchayat office', te: 'గ్రామ పంచాయతీ కార్యాలయం' },
    where: { en: 'Main road, next to the old banyan tree', te: 'ప్రధాన రహదారి, పాత మర్రి చెట్టు పక్కన' },
    hours: { en: 'Mon–Sat, 10 am – 5 pm', te: 'సోమ–శని, ఉదయం 10 – సాయంత్రం 5' },
    services: {
      en: 'Certificates, tax receipts, Gram Sabha notices',
      te: 'ధృవపత్రాలు, పన్ను రసీదులు, గ్రామ సభ ప్రకటనలు',
    },
    reviewedDay: -14,
  },
  {
    id: 'dir-c2',
    villageId: 'chintalapadu',
    category: 'health',
    name: { en: 'Primary Health Centre', te: 'ప్రాథమిక ఆరోగ్య కేంద్రం' },
    where: { en: 'Near the bus stop, behind the post office', te: 'బస్ స్టాప్ దగ్గర, తపాలా కార్యాలయం వెనుక' },
    hours: { en: 'Mon–Sat, 9 am – 4 pm', te: 'సోమ–శని, ఉదయం 9 – సాయంత్రం 4' },
    services: {
      en: 'Outpatient care, vaccinations, health camps',
      te: 'ఓపీ సేవలు, టీకాలు, ఆరోగ్య శిబిరాలు',
    },
    reviewedDay: -10,
  },
  {
    id: 'dir-c3',
    villageId: 'chintalapadu',
    category: 'school',
    name: { en: 'Government Primary School', te: 'ప్రభుత్వ ప్రాథమిక పాఠశాల' },
    where: { en: 'School road, opposite the playground', te: 'పాఠశాల రోడ్డు, ఆటస్థలం ఎదురుగా' },
    hours: { en: 'Mon–Sat, 9:30 am – 4 pm', te: 'సోమ–శని, ఉదయం 9:30 – సాయంత్రం 4' },
    services: { en: 'Classes 1–5, midday meal', te: '1–5 తరగతులు, మధ్యాహ్న భోజనం' },
    reviewedDay: -20,
  },
  {
    id: 'dir-c4',
    villageId: 'chintalapadu',
    category: 'transport',
    name: { en: 'Bus stop at the main junction', te: 'ప్రధాన జంక్షన్‌లో బస్ స్టాప్' },
    where: { en: 'Main junction, near the tea stall', te: 'ప్రధాన జంక్షన్, టీ దుకాణం దగ్గర' },
    hours: {
      en: 'First bus about 6 am, last bus about 8 pm',
      te: 'మొదటి బస్సు సుమారు ఉదయం 6, చివరి బస్సు సుమారు రాత్రి 8',
    },
    services: {
      en: 'Buses to the mandal office and the district town',
      te: 'మండల కార్యాలయం, జిల్లా పట్టణానికి బస్సులు',
    },
    reviewedDay: -30,
  },
  {
    id: 'dir-c5',
    villageId: 'chintalapadu',
    category: 'utility',
    name: { en: 'Fair price shop', te: 'రేషన్ దుకాణం' },
    where: { en: 'Behind the Panchayat office', te: 'పంచాయతీ కార్యాలయం వెనుక' },
    hours: {
      en: 'First 15 days of each month, 9 am – 1 pm',
      te: 'ప్రతి నెల మొదటి 15 రోజులు, ఉదయం 9 – మధ్యాహ్నం 1',
    },
    services: { en: 'Subsidised grain distribution', te: 'రాయితీ ధాన్యం పంపిణీ' },
    reviewedDay: -7,
  },
  {
    id: 'dir-s1',
    villageId: 'sundarapuram',
    category: 'panchayat',
    name: { en: 'Gram Panchayat office', te: 'గ్రామ పంచాయతీ కార్యాలయం' },
    where: { en: 'Beside the village library', te: 'గ్రామ గ్రంథాలయం పక్కన' },
    hours: { en: 'Mon–Sat, 10 am – 5 pm', te: 'సోమ–శని, ఉదయం 10 – సాయంత్రం 5' },
    services: {
      en: 'Certificates, tax receipts, ward member meetings',
      te: 'ధృవపత్రాలు, పన్ను రసీదులు, వార్డు సభ్యుల సమావేశాలు',
    },
    reviewedDay: -12,
  },
  {
    id: 'dir-s2',
    villageId: 'sundarapuram',
    category: 'health',
    name: { en: 'Health sub-centre', te: 'ఉప ఆరోగ్య కేంద్రం' },
    where: { en: 'Near the temple tank', te: 'గుడి కోనేరు దగ్గర' },
    hours: { en: 'Mon–Fri, 9 am – 1 pm', te: 'సోమ–శుక్ర, ఉదయం 9 – మధ్యాహ్నం 1' },
    services: {
      en: 'First aid, vaccinations, health advice',
      te: 'ప్రథమ చికిత్స, టీకాలు, ఆరోగ్య సలహా',
    },
    reviewedDay: -9,
  },
  {
    id: 'dir-s3',
    villageId: 'sundarapuram',
    category: 'school',
    name: { en: 'Government High School', te: 'ప్రభుత్వ ఉన్నత పాఠశాల' },
    where: { en: 'Road to the river, near the old bridge', te: 'నది వైపు రోడ్డు, పాత వంతెన దగ్గర' },
    hours: { en: 'Mon–Sat, 9:30 am – 4 pm', te: 'సోమ–శని, ఉదయం 9:30 – సాయంత్రం 4' },
    services: { en: 'Classes 6–10, library corner', te: '6–10 తరగతులు, గ్రంథాలయ మూల' },
    reviewedDay: -18,
  },
  {
    id: 'dir-s4',
    villageId: 'sundarapuram',
    category: 'transport',
    name: { en: 'Temple junction bus stop', te: 'గుడి జంక్షన్ బస్ స్టాప్' },
    where: {
      en: 'Temple junction (temporary stop during road repair)',
      te: 'గుడి జంక్షన్ (రోడ్డు మరమ్మత్తు సమయంలో తాత్కాలిక స్టాప్)',
    },
    hours: {
      en: 'About one bus an hour, 6 am – 7 pm',
      te: 'ఉదయం 6 నుండి సాయంత్రం 7 వరకు సుమారు గంటకో బస్సు',
    },
    services: { en: 'Buses to the district town', te: 'జిల్లా పట్టణానికి బస్సులు' },
    reviewedDay: -1,
  },
  {
    id: 'dir-s5',
    villageId: 'sundarapuram',
    category: 'utility',
    name: { en: 'Community water tank', te: 'సామూహిక నీటి ట్యాంక్' },
    where: { en: 'Centre of the village, near the library', te: 'గ్రామ మధ్యలో, గ్రంథాలయం దగ్గర' },
    hours: { en: 'Water supply 6–8 am and 5–7 pm', te: 'నీటి సరఫరా ఉదయం 6–8, సాయంత్రం 5–7' },
    services: { en: 'Drinking water supply', te: 'తాగునీటి సరఫరా' },
    reviewedDay: -5,
  },
];
