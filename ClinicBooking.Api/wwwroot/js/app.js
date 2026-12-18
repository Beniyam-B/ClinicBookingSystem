'use strict';

/* ============================================================
   Clinic Booking front end (vanilla JS, no build step)
   Talks to the same-origin API under /api/v1 and /hubs/appointments
   ============================================================ */

const SESSION_KEY = 'clinic.session';

const NAV = [
  { id: 'book', label: 'Book', icon: 'calendarPlus', roles: ['Patient', 'Admin'] },
  { id: 'appointments', label: 'Appointments', icon: 'list', roles: ['Patient', 'Doctor', 'Admin'] },
  { id: 'documents', label: 'Documents', icon: 'file', roles: ['Patient', 'Doctor', 'Admin'] },
  { id: 'assistant', label: 'Find a specialty', icon: 'message', roles: ['Patient', 'Doctor', 'Admin'] },
  { id: 'patients', label: 'Patients', icon: 'users', roles: ['Doctor', 'Admin'] },
  { id: 'admin', label: 'Admin', icon: 'shield', roles: ['Admin'] }
];

const ICONS = {
  calendarPlus: '<rect x="3" y="4" width="18" height="18" rx="2"/><path d="M16 2v4M8 2v4M3 10h18M12 14v4M10 16h4"/>',
  list: '<path d="M8 6h13M8 12h13M8 18h13M3 6h.01M3 12h.01M3 18h.01"/>',
  file: '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><path d="M14 2v6h6"/>',
  message: '<path d="M21 11.5a8.5 8.5 0 0 1-12.6 7.4L3 21l2.1-5.4A8.5 8.5 0 1 1 21 11.5z"/>',
  users: '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.9M16 3.1a4 4 0 0 1 0 7.8"/>',
  shield: '<path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/>',
  logout: '<path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><path d="M16 17l5-5-5-5M21 12H9"/>',
  check: '<path d="M20 6L9 17l-5-5"/>',
  x: '<path d="M18 6L6 18M6 6l12 12"/>',
  upload: '<path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><path d="M17 8l-5-5-5 5M12 3v12"/>',
  download: '<path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><path d="M7 10l5 5 5-5M12 15V3"/>',
  refresh: '<path d="M21 12a9 9 0 1 1-3-6.7L21 8"/><path d="M21 3v5h-5"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  chevL: '<path d="M15 18l-6-6 6-6"/>',
  chevR: '<path d="M9 18l6-6-6-6"/>'
};

const state = {
  session: null,
  doctors: [],
  feed: [],
  live: 'Offline',
  connection: null,
  onData: null,
  booking: { doctorId: null, specialty: '', day: null, slot: null, duration: 30, reason: '', patientId: '' }
};

/* ---------- helpers ---------- */
const $ = (selector, root = document) => root.querySelector(selector);

function h(tag, attrs, ...kids) {
  const node = document.createElement(tag);
  for (const [key, value] of Object.entries(attrs || {})) {
    if (value === false || value == null) continue;
    if (key === 'class') node.className = value;
    else if (key.startsWith('on')) node.addEventListener(key.slice(2).toLowerCase(), value);
    else if (['value', 'checked', 'disabled', 'selected'].includes(key)) node[key] = value;
    else node.setAttribute(key, value === true ? '' : value);
  }
  node.append(...kids.flat().filter(kid => kid != null && kid !== false));
  return node;
}

function icon(name) {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  svg.setAttribute('viewBox', '0 0 24 24');
  svg.setAttribute('class', 'icon');
  svg.setAttribute('aria-hidden', 'true');
  svg.innerHTML = ICONS[name];
  return svg;
}

const dayFmt = new Intl.DateTimeFormat('en-GB', { weekday: 'short', day: 'numeric', month: 'short', timeZone: 'UTC' });
const weekdayFmt = new Intl.DateTimeFormat('en-GB', { weekday: 'short', timeZone: 'UTC' });
const timeFmt = new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit', hour12: false, timeZone: 'UTC' });
const stampFmt = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit', hour12: false, timeZone: 'UTC' });

const fmtDay = iso => dayFmt.format(new Date(iso));
const fmtTime = iso => timeFmt.format(new Date(iso));
const fmtDayTime = iso => `${fmtDay(iso)} at ${fmtTime(iso)}`;
const isoDay = offset => new Date(Date.now() + offset * 86400000).toISOString().slice(0, 10);
const plural = (n, word) => `${n} ${word}${n === 1 ? '' : 's'}`;

function skeletons(count) {
  return Array.from({ length: count }, () => h('div', { class: 'skeleton' }));
}

function toast(message, kind) {
  const box = h('div', { class: 'toast' + (kind === 'error' ? ' error' : '') }, message);
  $('#toasts').append(box);
  setTimeout(() => {
    box.classList.add('leaving');
    setTimeout(() => box.remove(), 300);
  }, kind === 'error' ? 6000 : 3500);
}

async function withLoading(button, work) {
  button.disabled = true;
  button.classList.add('loading');
  try {
    return await work();
  } finally {
    button.classList.remove('loading');
    button.disabled = false;
  }
}

/* ---------- API ---------- */
class ApiError extends Error {
  constructor(status, message) { super(message); this.status = status; }
}

async function api(path, opts = {}) {
  const headers = {};
  if (state.session) headers.Authorization = 'Bearer ' + state.session.accessToken;

  let body;
  if (opts.form) {
    body = opts.form;
  } else if (opts.body !== undefined) {
    headers['Content-Type'] = 'application/json';
    body = JSON.stringify(opts.body);
  }

  if (opts.method && opts.method !== 'GET') state.lastWrite = Date.now();

  let res;
  try {
    res = await fetch('/api/v1' + path, { method: opts.method || 'GET', headers, body });
  } catch {
    throw new ApiError(0, 'Cannot reach the API. Check that it is running.');
  }

  if (res.status === 401 && state.session) {
    signOut();
    throw new ApiError(401, 'Your session expired. Sign in again.');
  }
  if (res.status === 429) throw new ApiError(429, 'Too many requests. Wait a minute and try again.');

  if (!res.ok) {
    const problem = await res.json().catch(() => null);
    const firstError = problem && problem.errors ? Object.values(problem.errors).flat()[0] : null;
    throw new ApiError(res.status, firstError || (problem && (problem.detail || problem.title)) || `Request failed (${res.status}).`);
  }

  if (res.status === 204) return null;
  if (opts.blob) return res.blob();
  return res.json();
}

/* ---------- session ---------- */
function loadSession() {
  try {
    const saved = JSON.parse(sessionStorage.getItem(SESSION_KEY) || 'null');
    if (saved && new Date(saved.expiresAtUtc) > new Date()) state.session = saved;
  } catch { /* ignore broken storage */ }
}

function startSession(response, email) {
  state.session = {
    accessToken: response.accessToken,
    expiresAtUtc: response.expiresAtUtc,
    role: response.role,
    patientId: response.patientId,
    doctorId: response.doctorId,
    email
  };
  sessionStorage.setItem(SESSION_KEY, JSON.stringify(state.session));
  state.feed = [];
  state.doctors = [];
  state.booking = { doctorId: null, specialty: '', day: null, slot: null, duration: 30, reason: '', patientId: '' };
  if (location.hash) location.hash = '';
  renderShell();
}

function signOut() {
  if (state.connection) state.connection.stop();
  state.connection = null;
  state.session = null;
  state.onData = null;
  sessionStorage.removeItem(SESSION_KEY);
  if (location.hash) location.hash = '';
  renderAuth();
}

async function login(email, password) {
  try {
    const response = await api('/auth/login', { method: 'POST', body: { email, password } });
    startSession(response, email);
  } catch (error) {
    toast(error.message, 'error');
  }
}

/* ---------- realtime ---------- */
function setLive(text) {
  state.live = text;
  document.querySelectorAll('.live-status').forEach(el => {
    el.textContent = text;
    el.classList.toggle('is-live', text === 'Live');
  });
}

function fillFeed(list, freshFirst) {
  if (!state.feed.length) {
    list.replaceChildren(h('li', { class: 'muted' }, 'Nothing yet. Book or cancel a visit and it shows up here instantly.'));
    return;
  }
  list.replaceChildren(...state.feed.map((item, index) =>
    h('li', { class: freshFirst && index === 0 ? 'fresh' : null },
      h('span', {}, item.text),
      h('span', { class: 'muted num' }, `${stampFmt.format(item.at)} UTC `, h('span', { class: 'mono' }, '#' + item.id)))));
}

function pushFeed(text, id) {
  state.feed.unshift({ text, id, at: new Date() });
  state.feed.length = Math.min(state.feed.length, 12);
  document.querySelectorAll('.feed').forEach(list => fillFeed(list, true));
}

const ownAction = () => Date.now() - (state.lastWrite || 0) < 4000;

async function startRealtime() {
  if (!window.signalR) { setLive('Offline'); return; }
  const connection = new signalR.HubConnectionBuilder()
    .withUrl('/hubs/appointments', { accessTokenFactory: () => state.session ? state.session.accessToken : '' })
    .withAutomaticReconnect()
    .build();

  connection.on('AppointmentBooked', a => {
    const text = `${a.patientName} booked ${a.doctorName} for ${fmtDayTime(a.startTime)}`;
    pushFeed(text, a.id);
    if (!ownAction()) toast(text);
    if (state.onData) state.onData();
  });
  connection.on('AppointmentStatusChanged', a => {
    const text = `${a.patientName}'s visit with ${a.doctorName} is now ${a.status.toLowerCase()}`;
    pushFeed(text, a.id);
    if (!ownAction()) toast(text);
    if (state.onData) state.onData();
  });
  connection.onreconnecting(() => setLive('Reconnecting'));
  connection.onreconnected(() => setLive('Live'));
  connection.onclose(() => setLive('Offline'));

  try {
    await connection.start();
    state.connection = connection;
    setLive('Live');
  } catch {
    setLive('Offline');
  }
}

/* ---------- shared data ---------- */
async function ensureDoctors() {
  if (!state.doctors.length) state.doctors = (await api('/doctors?pageSize=100')).items;
  return state.doctors;
}

function makePager(go) {
  const previous = h('button', { class: 'btn', type: 'button' }, icon('chevL'), 'Previous');
  const next = h('button', { class: 'btn', type: 'button' }, 'Next', icon('chevR'));
  const label = h('span', {});
  previous.addEventListener('click', () => go(-1));
  next.addEventListener('click', () => go(1));
  return {
    el: h('div', { class: 'pager' }, previous, label, next),
    update(page, totalPages) {
      const pages = Math.max(totalPages, 1);
      label.textContent = `Page ${page} of ${pages}`;
      previous.disabled = page <= 1;
      next.disabled = page >= pages;
    }
  };
}

/* ============================================================
   Auth screen
   ============================================================ */
function renderAuth() {
  const app = $('#app');
  let mode = 'login';

  const headline = h('h1', { class: 'display is-loading' });
  const list = h('ul', { class: 'avail tray' }, ...skeletons(5).map(s => h('li', { class: 'skeleton' })));
  const card = h('section', { class: 'panel auth-card' });

  app.replaceChildren(h('div', { class: 'auth' },
    h('section', { class: 'stack-lg' }, headline, list),
    card));

  loadPreview(headline, list);
  drawForm();

  function drawForm() {
    if (mode === 'login') drawLogin(); else drawRegister();
  }

  function drawLogin() {
    const email = h('input', { class: 'field', type: 'email', placeholder: 'Email', 'aria-label': 'Email', autocomplete: 'username', required: true });
    const password = h('input', { class: 'field', type: 'password', placeholder: 'Password', 'aria-label': 'Password', autocomplete: 'current-password', required: true });
    const submit = h('button', { class: 'btn primary cta', type: 'submit' }, 'Sign in');

    const demos = [
      ['Patient', 'abel@example.com', 'Patient#12345'],
      ['Doctor', 'selam@clinic.com', 'Doctor#12345'],
      ['Admin', 'admin@clinic.com', 'Admin#12345']
    ].map(([label, mail, pass]) => {
      const button = h('button', { class: 'btn', type: 'button' }, label);
      button.addEventListener('click', () => withLoading(button, () => login(mail, pass)));
      return button;
    });

    const form = h('form', { novalidate: true }, email, password, submit);
    form.addEventListener('submit', event => {
      event.preventDefault();
      if (!email.value || !password.value) { toast('Enter your email and password.', 'error'); return; }
      withLoading(submit, () => login(email.value.trim(), password.value));
    });

    const toRegister = h('button', { class: 'btn switch', type: 'button' }, 'Create a patient account');
    toRegister.addEventListener('click', () => { mode = 'register'; drawForm(); });

    card.replaceChildren(
      h('h2', {}, 'Sign in to manage your visits'),
      form,
      h('div', { class: 'stack' }, h('p', { class: 'muted' }, 'Try a demo account'), h('div', { class: 'demo-row' }, ...demos)),
      toRegister);
  }

  function drawRegister() {
    const fullName = h('input', { class: 'field', placeholder: 'Full name', 'aria-label': 'Full name', autocomplete: 'name' });
    const email = h('input', { class: 'field', type: 'email', placeholder: 'Email', 'aria-label': 'Email', autocomplete: 'email' });
    const phone = h('input', { class: 'field', type: 'tel', placeholder: 'Phone', 'aria-label': 'Phone', autocomplete: 'tel' });
    const dob = h('input', { class: 'field', type: 'date', 'aria-label': 'Date of birth', max: isoDay(-1) });
    const password = h('input', { class: 'field', type: 'password', placeholder: 'Password, 8+ characters with a letter and a digit', 'aria-label': 'Password', autocomplete: 'new-password' });
    const submit = h('button', { class: 'btn primary cta', type: 'submit' }, 'Create account');

    const form = h('form', { novalidate: true }, fullName, email, phone, dob, password, submit);
    form.addEventListener('submit', event => {
      event.preventDefault();
      withLoading(submit, async () => {
        try {
          const body = { fullName: fullName.value, email: email.value.trim(), phone: phone.value, dateOfBirth: dob.value || null, password: password.value };
          const response = await api('/auth/register', { method: 'POST', body });
          startSession(response, body.email);
        } catch (error) {
          toast(error.message, 'error');
        }
      });
    });

    const toLogin = h('button', { class: 'btn switch', type: 'button' }, 'I already have an account');
    toLogin.addEventListener('click', () => { mode = 'login'; drawForm(); });

    card.replaceChildren(h('h2', {}, 'Create your patient account'), form, toLogin);
  }
}

async function loadPreview(headline, list) {
  try {
    const doctors = (await api('/doctors?pageSize=100')).items;
    const days = [1, 2, 3].map(isoDay);
    const rows = await Promise.all(doctors.map(async doctor => {
      for (const day of days) {
        const slots = await api(`/doctors/${doctor.id}/slots?date=${day}`);
        if (slots.length) return { doctor, slot: slots[0] };
      }
      return { doctor, slot: null };
    }));

    const free = rows.filter(row => row.slot).length;
    headline.classList.remove('is-loading');
    headline.textContent = `${plural(free, 'doctor')} can see you in the next three days`;
    list.replaceChildren(...rows.slice(0, 6).map(({ doctor, slot }) =>
      h('li', {},
        h('div', {}, h('strong', {}, doctor.fullName), h('div', { class: 'muted' }, doctor.specialty)),
        h('div', { class: 'when num' }, slot ? fmtDayTime(slot.startTime) : 'Fully booked'))));
  } catch (error) {
    headline.classList.remove('is-loading');
    headline.textContent = 'Book a clinic visit in under a minute';
    list.replaceChildren(h('li', { class: 'muted' }, error.message));
  }
}

/* ============================================================
   App shell and routing
   ============================================================ */
function allowedNav() {
  return NAV.filter(item => item.roles.includes(state.session.role));
}

function currentRoute() {
  const wanted = location.hash.replace('#', '');
  const nav = allowedNav();
  return (nav.find(item => item.id === wanted) || nav[0]).id;
}

function renderShell() {
  const session = state.session;
  const nav = h('nav', { class: 'nav', 'aria-label': 'Main' }, ...allowedNav().map(item =>
    h('a', { href: '#' + item.id, 'data-route': item.id }, icon(item.icon), item.label)));

  const signOutButton = h('button', { class: 'btn', type: 'button' }, icon('logout'), 'Sign out');
  signOutButton.addEventListener('click', signOut);

  $('#app').replaceChildren(h('div', { class: 'shell' },
    h('header', { class: 'topbar' },
      h('a', { class: 'brand', href: '#' }, icon('plus'), 'Clinic Booking'),
      nav,
      h('div', { class: 'who' }, h('strong', {}, session.email), h('span', { class: 'muted' }, session.role)),
      signOutButton),
    h('main', { id: 'view', class: 'view' })));

  route();
  startRealtime();
}

const VIEWS = {
  book: bookView,
  appointments: appointmentsView,
  documents: documentsView,
  assistant: assistantView,
  patients: patientsView,
  admin: adminView
};

function route() {
  if (!state.session) return;
  const id = currentRoute();
  state.onData = null;
  document.querySelectorAll('.nav a').forEach(link => {
    if (link.dataset.route === id) link.setAttribute('aria-current', 'page'); else link.removeAttribute('aria-current');
  });
  $('#view').replaceChildren(VIEWS[id]());
  window.scrollTo(0, 0);
}

window.addEventListener('hashchange', route);

/* ============================================================
   Book (the main feature)
   ============================================================ */
function bookView() {
  const b = state.booking;
  const isAdmin = state.session.role === 'Admin';
  let slotsRequest = 0;

  const title = h('h1', { class: 'display is-loading' });
  const specialty = h('select', { class: 'field inline', 'aria-label': 'Specialty' });
  const doctorTray = h('div', { class: 'tray doctor-list', role: 'radiogroup', 'aria-label': 'Doctors' }, ...skeletons(4));
  const dateTray = h('div', { class: 'tray dates', role: 'group', 'aria-label': 'Day' });
  const slotTray = h('div', { class: 'tray slots', 'aria-live': 'polite' }, ...skeletons(8));
  const reason = h('textarea', { class: 'field', rows: 3, maxlength: 200, placeholder: 'What is the visit for? For example: persistent cough for a week', 'aria-label': 'Reason for the visit' });
  const duration = h('select', { class: 'field inline', 'aria-label': 'Length of visit' },
    ...[15, 30, 45, 60].map(m => h('option', { value: String(m), selected: m === b.duration }, `${m} min`)));
  const patientSelect = h('select', { class: 'field', 'aria-label': 'Patient' });
  const cta = h('button', { class: 'btn primary cta', type: 'button', disabled: true }, 'Choose a time');

  const nextBody = h('div', { class: 'stack' }, ...skeletons(2));
  const nextPanel = h('section', { class: 'panel' }, h('h2', {}, isAdmin ? 'Next appointment in the clinic' : 'Your next appointment'), nextBody);
  const live = h('span', { class: 'live-status' + (state.live === 'Live' ? ' is-live' : '') }, state.live);
  const feed = h('ul', { class: 'feed tray' });
  fillFeed(feed, false);

  reason.value = b.reason;

  /* --- rendering --- */
  function selectedDoctor() { return state.doctors.find(d => d.id === b.doctorId); }

  function updateTitle() {
    title.classList.remove('is-loading');
    const doctor = selectedDoctor();
    title.textContent = doctor ? `Book a visit with ${doctor.fullName}` : 'Choose a doctor to see free times';
  }

  function updateCta() {
    const ready = b.doctorId && b.slot && b.reason.trim().length >= 3 && (!isAdmin || b.patientId);
    cta.disabled = !ready;
    cta.textContent = b.slot ? `Book ${fmtDayTime(b.slot)}` : 'Choose a time';
  }

  function renderDoctors() {
    const visible = state.doctors.filter(d => !b.specialty || d.specialty === b.specialty);
    doctorTray.replaceChildren(...visible.map(d => {
      const button = h('button', { class: 'doctor', type: 'button', role: 'radio', 'aria-checked': String(d.id === b.doctorId) },
        h('span', { class: 'doctor-name' }, d.fullName),
        h('span', { class: 'doctor-spec' }, d.specialty));
      button.addEventListener('click', () => {
        b.doctorId = d.id;
        b.slot = null;
        renderDoctors();
        updateTitle();
        updateCta();
        loadSlots();
      });
      return button;
    }));
  }

  function renderDates() {
    dateTray.replaceChildren(...Array.from({ length: 7 }, (_, offset) => {
      const key = isoDay(offset);
      const date = new Date(key + 'T00:00:00Z');
      const button = h('button', { class: 'date', type: 'button', 'aria-pressed': String(key === b.day) },
        h('small', {}, weekdayFmt.format(date)),
        h('b', {}, String(date.getUTCDate())));
      button.addEventListener('click', () => {
        b.day = key;
        b.slot = null;
        renderDates();
        updateCta();
        loadSlots();
      });
      return button;
    }));
  }

  async function loadSlots() {
    const request = ++slotsRequest;
    if (!b.doctorId) return;
    slotTray.replaceChildren(...skeletons(8));
    let slots;
    try {
      slots = await api(`/doctors/${b.doctorId}/slots?date=${b.day}`);
    } catch (error) {
      if (request === slotsRequest) slotTray.replaceChildren(h('p', { class: 'empty muted' }, error.message));
      return;
    }
    if (request !== slotsRequest) return;
    if (b.slot && !slots.some(s => s.startTime === b.slot)) b.slot = null;

    if (!slots.length) {
      slotTray.replaceChildren(h('div', { class: 'empty' }, h('strong', {}, `No free times on ${fmtDay(b.day + 'T00:00:00Z')}`), h('p', { class: 'muted' }, 'Pick another day above.')));
    } else {
      slotTray.replaceChildren(...slots.map(slot => {
        const button = h('button', { class: 'slot', type: 'button', 'aria-pressed': String(slot.startTime === b.slot) }, fmtTime(slot.startTime));
        button.addEventListener('click', () => {
          b.slot = slot.startTime;
          slotTray.querySelectorAll('.slot').forEach(el => el.setAttribute('aria-pressed', 'false'));
          button.setAttribute('aria-pressed', 'true');
          updateCta();
        });
        return button;
      }));
    }
    updateCta();
  }

  async function loadNext() {
    try {
      const page = await api('/appointments?status=Scheduled&page=1&pageSize=1');
      const a = page.items[0];
      if (!a) {
        nextBody.replaceChildren(h('p', { class: 'muted' }, 'Nothing scheduled. Pick a time to get started.'));
        return;
      }
      nextBody.replaceChildren(
        h('div', { class: 'stack' },
          h('p', { class: 'muted num' }, fmtDay(a.startTime)),
          h('p', { class: 'next-time' }, fmtTime(a.startTime))),
        h('div', {},
          h('strong', {}, isAdmin ? `${a.patientName} with ${a.doctorName}` : a.doctorName),
          h('p', { class: 'muted' }, a.reason)));
    } catch (error) {
      nextBody.replaceChildren(h('p', { class: 'muted' }, error.message));
    }
  }

  /* --- events --- */
  specialty.addEventListener('change', () => {
    b.specialty = specialty.value;
    const visible = state.doctors.filter(d => !b.specialty || d.specialty === b.specialty);
    if (!visible.some(d => d.id === b.doctorId)) { b.doctorId = visible[0] ? visible[0].id : null; b.slot = null; loadSlots(); }
    renderDoctors();
    updateTitle();
    updateCta();
  });
  reason.addEventListener('input', () => { b.reason = reason.value; updateCta(); });
  duration.addEventListener('change', () => { b.duration = Number(duration.value); });
  patientSelect.addEventListener('change', () => { b.patientId = patientSelect.value; updateCta(); });

  cta.addEventListener('click', () => {
    const doctor = selectedDoctor();
    const body = { doctorId: b.doctorId, startTime: b.slot, durationMinutes: b.duration, reason: b.reason.trim() };
    if (isAdmin) body.patientId = Number(b.patientId);
    const when = fmtDayTime(b.slot);
    withLoading(cta, async () => {
      try {
        await api('/appointments', { method: 'POST', body });
        toast(`Booked ${when} with ${doctor.fullName}`);
        b.slot = null;
        b.reason = '';
        reason.value = '';
        await Promise.all([loadSlots(), loadNext()]);
        nextPanel.classList.remove('flash');
        void nextPanel.offsetWidth;
        nextPanel.classList.add('flash');
      } catch (error) {
        toast(error.message, 'error');
        if (error.status === 409) loadSlots();
      }
    }).then(updateCta);
  });

  state.onData = () => { loadSlots(); loadNext(); };

  /* --- initial load --- */
  (async () => {
    try {
      await ensureDoctors();
      if (!state.doctors.some(d => d.id === b.doctorId)) b.doctorId = state.doctors[0] ? state.doctors[0].id : null;
      if (!b.day) b.day = isoDay(1);

      const names = [...new Set(state.doctors.map(d => d.specialty))].sort();
      specialty.replaceChildren(h('option', { value: '' }, 'All specialties'), ...names.map(n => h('option', { value: n, selected: n === b.specialty }, n)));

      if (isAdmin) {
        const patients = (await api('/patients?pageSize=100')).items;
        patientSelect.replaceChildren(...patients.map(p => h('option', { value: String(p.id) }, p.fullName)));
        if (!b.patientId && patients[0]) b.patientId = String(patients[0].id);
        patientSelect.value = b.patientId;
      }

      renderDoctors();
      renderDates();
      updateTitle();
      updateCta();
      loadSlots();
    } catch (error) {
      title.classList.remove('is-loading');
      title.textContent = 'Doctors could not be loaded';
      toast(error.message, 'error');
    }
  })();
  loadNext();

  return h('div', { class: 'book' },
    h('section', { class: 'book-main' },
      title,
      h('div', { class: 'stack' }, h('div', { class: 'row' }, specialty), doctorTray),
      h('div', { class: 'stack' }, dateTray, slotTray, h('p', { class: 'muted' }, 'Times are in UTC. The clinic is open 09:00 to 17:00.')),
      h('div', { class: 'book-form' },
        isAdmin ? patientSelect : null,
        reason,
        h('div', { class: 'book-actions' }, duration, cta))),
    h('aside', { class: 'book-side' },
      nextPanel,
      h('section', { class: 'panel' }, h('div', { class: 'row between' }, h('h2', {}, 'Live activity'), live), feed)));
}

/* ============================================================
   Appointments
   ============================================================ */
function appointmentsView() {
  const role = state.session.role;
  const q = { page: 1, status: 'Scheduled' };

  const title = h('h1', { class: 'display is-loading' });
  const status = h('select', { class: 'field inline', 'aria-label': 'Status' },
    ...[['Scheduled', 'Scheduled'], ['Completed', 'Completed'], ['Cancelled', 'Cancelled'], ['', 'All statuses']]
      .map(([value, label]) => h('option', { value, selected: value === q.status }, label)));
  const list = h('div', { class: 'tray rows' }, ...skeletons(5));
  const pager = makePager(step => { q.page += step; load(); });

  status.addEventListener('change', () => { q.status = status.value; q.page = 1; load(); });

  async function load() {
    list.replaceChildren(...skeletons(5));
    try {
      const params = new URLSearchParams({ page: q.page, pageSize: 8 });
      if (q.status) params.set('status', q.status);
      const data = await api('/appointments?' + params);

      const word = q.status ? q.status.toLowerCase() + ' ' : '';
      const noun = `${data.totalCount} ${word}appointment${data.totalCount === 1 ? '' : 's'}`;
      title.classList.remove('is-loading');
      title.textContent = role === 'Admin' ? `The clinic has ${noun}` : `You have ${noun}`;
      pager.update(data.page, data.totalPages);

      if (!data.items.length) {
        list.replaceChildren(h('div', { class: 'empty-state' },
          h('strong', {}, 'No appointments match this filter'),
          h('p', { class: 'muted' }, role === 'Doctor' ? 'New bookings for you appear here as they happen.' : 'Book a visit and it will appear here.')));
        return;
      }
      list.replaceChildren(...data.items.map(row));
    } catch (error) {
      title.classList.remove('is-loading');
      title.textContent = 'Appointments could not be loaded';
      list.replaceChildren(h('div', { class: 'empty-state' }, h('p', { class: 'muted' }, error.message)));
    }
  }

  function row(a) {
    const who = role === 'Patient' ? a.doctorName : role === 'Doctor' ? a.patientName : `${a.patientName} with ${a.doctorName}`;
    const actions = h('div', { class: 'actions' });

    if (a.status === 'Scheduled') {
      if (role !== 'Patient') {
        const complete = h('button', { class: 'btn', type: 'button' }, icon('check'), 'Complete');
        complete.addEventListener('click', () => withLoading(complete, async () => {
          try {
            await api(`/appointments/${a.id}/status`, { method: 'PATCH', body: { status: 'Completed' } });
            toast('Appointment completed');
            await load();
          } catch (error) { toast(error.message, 'error'); }
        }));
        actions.append(complete);
      }

      const label = h('span', {}, 'Cancel');
      const cancel = h('button', { class: 'btn danger', type: 'button' }, icon('x'), label);
      let armed = false;
      cancel.addEventListener('click', () => {
        if (!armed) {
          armed = true;
          cancel.classList.add('armed');
          label.textContent = 'Confirm cancel';
          setTimeout(() => { armed = false; cancel.classList.remove('armed'); label.textContent = 'Cancel'; }, 3000);
          return;
        }
        withLoading(cancel, async () => {
          try {
            await api(`/appointments/${a.id}`, { method: 'DELETE' });
            toast('Appointment cancelled');
            await load();
          } catch (error) { toast(error.message, 'error'); }
        });
      });
      actions.append(cancel);
    }

    return h('div', { class: 'item' },
      h('div', { class: 'when' }, h('span', { class: 'muted' }, fmtDay(a.startTime)), h('b', {}, fmtTime(a.startTime))),
      h('div', {},
        h('strong', {}, who),
        h('p', { class: 'muted' }, a.reason),
        h('p', { class: 'muted num' }, `${a.durationMinutes} min, ref `, h('span', { class: 'mono' }, '#' + a.id))),
      h('div', { class: 'stack' }, h('span', { class: 'st st-' + a.status }, a.status), actions));
  }

  state.onData = load;
  load();

  return h('div', { class: 'stack-lg' },
    h('div', { class: 'toolbar' }, title, status),
    list,
    pager.el);
}

/* ============================================================
   Documents
   ============================================================ */
function documentsView() {
  const session = state.session;
  const isPatient = session.role === 'Patient';
  let patientId = session.patientId;

  const title = h('h1', { class: 'display' }, isPatient ? 'Share a lab result or referral with your doctor' : 'Review and add patient documents');
  const picker = h('select', { class: 'field inline', 'aria-label': 'Patient' });
  const fileInput = h('input', { type: 'file', accept: '.pdf,.png,.jpg,.jpeg', hidden: true });
  const upload = h('button', { class: 'btn primary', type: 'button' }, icon('upload'), 'Upload a file');
  const list = h('div', { class: 'tray rows' }, ...skeletons(3));

  upload.addEventListener('click', () => fileInput.click());
  fileInput.addEventListener('change', () => {
    const file = fileInput.files[0];
    fileInput.value = '';
    if (!file) return;
    if (file.size > 5 * 1024 * 1024) { toast('That file is over 5 MB. Choose a smaller one.', 'error'); return; }
    withLoading(upload, async () => {
      try {
        const form = new FormData();
        form.append('file', file);
        await api(`/patients/${patientId}/documents`, { method: 'POST', form });
        toast(`${file.name} uploaded`);
        await load();
      } catch (error) { toast(error.message, 'error'); }
    });
  });

  picker.addEventListener('change', () => { patientId = Number(picker.value); load(); });

  async function load() {
    if (!patientId) { list.replaceChildren(h('div', { class: 'empty-state' }, h('p', { class: 'muted' }, 'Choose a patient first.'))); return; }
    list.replaceChildren(...skeletons(3));
    try {
      const docs = await api(`/patients/${patientId}/documents`);
      if (!docs.length) {
        list.replaceChildren(h('div', { class: 'empty-state' },
          h('strong', {}, 'No documents yet'),
          h('p', { class: 'muted' }, 'Upload a PDF, PNG or JPEG up to 5 MB.')));
        return;
      }
      list.replaceChildren(...docs.map(d => {
        const download = h('button', { class: 'btn', type: 'button' }, icon('download'), 'Download');
        download.addEventListener('click', () => withLoading(download, async () => {
          try {
            const blob = await api(`/patients/${d.patientId}/documents/${d.id}`, { blob: true });
            const url = URL.createObjectURL(blob);
            const link = h('a', { href: url, download: d.fileName });
            document.body.append(link);
            link.click();
            link.remove();
            setTimeout(() => URL.revokeObjectURL(url), 10000);
          } catch (error) { toast(error.message, 'error'); }
        }));
        return h('div', { class: 'item plain' },
          h('div', {}, h('strong', {}, d.fileName), h('p', { class: 'muted num' }, `${Math.max(1, Math.round(d.sizeBytes / 1024))} KB, uploaded ${stampFmt.format(new Date(d.uploadedAtUtc))} UTC`)),
          download);
      }));
    } catch (error) {
      list.replaceChildren(h('div', { class: 'empty-state' }, h('p', { class: 'muted' }, error.message)));
    }
  }

  if (!isPatient) {
    api('/patients?pageSize=100').then(page => {
      picker.replaceChildren(...page.items.map(p => h('option', { value: String(p.id) }, p.fullName)));
      patientId = page.items[0] ? page.items[0].id : null;
      load();
    }).catch(error => toast(error.message, 'error'));
  } else {
    load();
  }

  return h('div', { class: 'stack-lg' },
    title,
    h('div', { class: 'toolbar' }, isPatient ? h('span', {}) : picker, upload, fileInput),
    list);
}

/* ============================================================
   Find a specialty (AI triage)
   ============================================================ */
function assistantView() {
  const canBook = state.session.role !== 'Doctor';
  const symptoms = h('textarea', { class: 'field', rows: 4, maxlength: 1000, placeholder: 'Describe the symptoms. For example: itchy rash on both arms for three days', 'aria-label': 'Symptoms' });
  const submit = h('button', { class: 'btn primary cta', type: 'button' }, 'Suggest a specialty');
  const result = h('div', { class: 'stack-lg' });

  submit.addEventListener('click', () => {
    if (symptoms.value.trim().length < 5) { toast('Describe the symptoms in a few words first.', 'error'); return; }
    result.replaceChildren(...skeletons(3));
    withLoading(submit, async () => {
      try {
        const r = await api('/triage', { method: 'POST', body: { symptoms: symptoms.value.trim() } });
        result.replaceChildren(
          h('div', { class: 'stack' },
            h('h2', { class: 'display' }, `${r.suggestedSpecialty} fits these symptoms best`),
            h('p', {}, r.source === 'ai' ? 'Suggested by the AI assistant.' : 'Matched with the built-in symptom rules.'),
            h('p', { class: 'muted' }, r.disclaimer)),
          h('div', { class: 'tray rows' }, ...(r.doctors.length ? r.doctors.map(d => {
            const book = h('button', { class: 'btn primary', type: 'button' }, 'Choose a time');
            book.addEventListener('click', () => {
              state.booking.doctorId = d.id;
              state.booking.specialty = '';
              state.booking.slot = null;
              location.hash = '#book';
            });
            return h('div', { class: 'item plain' },
              h('div', {}, h('strong', {}, d.fullName), h('p', { class: 'muted' }, d.specialty)),
              canBook ? book : null);
          }) : [h('div', { class: 'empty-state' }, h('p', { class: 'muted' }, 'No doctor with this specialty is available yet.'))])));
      } catch (error) {
        result.replaceChildren();
        toast(error.message, 'error');
      }
    });
  });

  return h('div', { class: 'stack-lg' },
    h('h1', { class: 'display' }, 'Describe the symptoms to find the right specialist'),
    h('div', { class: 'stack' }, symptoms, submit),
    result);
}

/* ============================================================
   Patients (doctors and admins)
   ============================================================ */
function patientsView() {
  const q = { page: 1, search: '' };
  const title = h('h1', { class: 'display is-loading' });
  const search = h('input', { class: 'field', type: 'search', placeholder: 'Search by name', 'aria-label': 'Search patients' });
  const list = h('div', { class: 'tray rows' }, ...skeletons(6));
  const pager = makePager(step => { q.page += step; load(); });
  let timer;

  search.addEventListener('input', () => {
    clearTimeout(timer);
    timer = setTimeout(() => { q.search = search.value.trim(); q.page = 1; load(); }, 300);
  });

  async function load() {
    list.replaceChildren(...skeletons(6));
    try {
      const params = new URLSearchParams({ page: q.page, pageSize: 8, search: q.search });
      const data = await api('/patients?' + params);
      title.classList.remove('is-loading');
      title.textContent = q.search ? `${plural(data.totalCount, 'patient')} match "${q.search}"` : `${plural(data.totalCount, 'patient')} registered with the clinic`;
      pager.update(data.page, data.totalPages);
      list.replaceChildren(...(data.items.length ? data.items.map(p =>
        h('div', { class: 'item plain' },
          h('div', {}, h('strong', {}, p.fullName), h('p', { class: 'muted' }, p.email)),
          h('div', { class: 'muted num' }, p.phone, h('br'), `Born ${p.dateOfBirth}`))) :
        [h('div', { class: 'empty-state' }, h('strong', {}, 'No patients found'), h('p', { class: 'muted' }, 'Try a shorter name.'))]));
    } catch (error) {
      title.classList.remove('is-loading');
      title.textContent = 'Patients could not be loaded';
      list.replaceChildren(h('div', { class: 'empty-state' }, h('p', { class: 'muted' }, error.message)));
    }
  }

  load();
  return h('div', { class: 'stack-lg' }, h('div', { class: 'toolbar' }, title, search), list, pager.el);
}

/* ============================================================
   Admin: add doctors, read the email outbox
   ============================================================ */
function adminView() {
  const fullName = h('input', { class: 'field', placeholder: 'Full name, for example Dr. Eden Bekele', 'aria-label': 'Full name' });
  const specialty = h('input', { class: 'field', placeholder: 'Specialty', 'aria-label': 'Specialty', list: 'specialties' });
  const options = h('datalist', { id: 'specialties' });
  const email = h('input', { class: 'field', type: 'email', placeholder: 'Work email', 'aria-label': 'Work email' });
  const password = h('input', { class: 'field', type: 'password', placeholder: 'Starting password, 8+ characters', 'aria-label': 'Starting password', autocomplete: 'new-password' });
  const add = h('button', { class: 'btn primary cta', type: 'button' }, 'Add doctor');

  const outbox = h('div', { class: 'tray rows' }, ...skeletons(4));
  const refresh = h('button', { class: 'btn', type: 'button' }, icon('refresh'), 'Refresh');

  ensureDoctors().then(doctors => options.replaceChildren(...[...new Set(doctors.map(d => d.specialty))].map(s => h('option', { value: s })))).catch(() => {});

  add.addEventListener('click', () => {
    if (!fullName.value.trim() || !specialty.value.trim() || !email.value.trim() || password.value.length < 8) {
      toast('Fill in every field. The password needs 8 or more characters.', 'error');
      return;
    }
    withLoading(add, async () => {
      try {
        const doctor = await api('/doctors', { method: 'POST', body: { fullName: fullName.value.trim(), specialty: specialty.value.trim(), email: email.value.trim(), password: password.value } });
        toast(`${doctor.fullName} added`);
        state.doctors = [];
        [fullName, specialty, email, password].forEach(input => { input.value = ''; });
      } catch (error) { toast(error.message, 'error'); }
    });
  });

  async function loadOutbox() {
    outbox.replaceChildren(...skeletons(4));
    try {
      const mails = await api('/admin/outbox');
      outbox.replaceChildren(...(mails.length ? mails.map(m =>
        h('div', { class: 'item plain' },
          h('div', {}, h('strong', {}, m.subject), h('p', { class: 'muted' }, 'To ' + m.to), h('p', {}, m.body)),
          h('time', { class: 'muted num' }, stampFmt.format(new Date(m.sentAtUtc))))) :
        [h('div', { class: 'empty-state' }, h('strong', {}, 'No emails sent yet'), h('p', { class: 'muted' }, 'Confirmations and reminders appear here.'))]));
    } catch (error) {
      outbox.replaceChildren(h('div', { class: 'empty-state' }, h('p', { class: 'muted' }, error.message)));
    }
  }
  refresh.addEventListener('click', () => withLoading(refresh, loadOutbox));

  state.onData = loadOutbox;
  loadOutbox();

  return h('div', { class: 'stack-lg' },
    h('h1', { class: 'display' }, 'Add a doctor and review every email the clinic sent'),
    h('div', { class: 'book even' },
      h('section', { class: 'panel' }, h('h2', {}, 'New doctor'), fullName, specialty, options, email, password, add),
      h('section', { class: 'stack' }, h('div', { class: 'row between' }, h('h2', {}, 'Email outbox'), refresh), outbox)));
}

/* ============================================================
   Boot
   ============================================================ */
loadSession();
if (state.session) renderShell(); else renderAuth();