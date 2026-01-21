/* =================== CLIENTS + WALK-INS (Glamoraa) =================== */
/* Paste this entire file as Asset/JS/client.js */

/* =================== VALIDATION HELPERS =================== */
const RE = {
    name: /^[A-Za-z\s]{2,50}$/,
    // For India-only: /^(?:\+91)?[6-9]\d{9}$/
    phone: /^\d{10}$/,
    email: /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/,
    amountInt: /^\d+$/,
};

function attachCustomerFormValidation(form) {
    if (!form) return () => false;
    form.setAttribute("novalidate", "novalidate");

    const nameEl = form.querySelector('input[name="name"]');
    const phoneEl = form.querySelector('input[name="phone"]');
    const emailEl = form.querySelector('input[name="email"]');
    const amtEl = form.querySelector('input[name="amount"]');

    if (!nameEl || !phoneEl || !emailEl || !amtEl) {
        return () => { showToast('Form inputs not found. Check input name="..." attributes.', 'error'); return false; };
    }

    const onName = () => { nameEl.value = nameEl.value.replace(/[^A-Za-z\s]/g, '').replace(/\s{2,}/g, ' ').trimStart(); };
    const onPhone = () => { phoneEl.value = phoneEl.value.replace(/\D/g, '').slice(0, 10); };
    const onAmt = () => { amtEl.value = amtEl.value.replace(/\D/g, ''); };

    ['input', 'keyup', 'change'].forEach(evt => {
        nameEl.addEventListener(evt, onName);
        phoneEl.addEventListener(evt, onPhone);
        amtEl.addEventListener(evt, onAmt);
    });

    return function validateOrToast() {
        const name = (nameEl.value || '').trim();
        const phone = (phoneEl.value || '').trim();
        const email = (emailEl.value || '').trim();
        const amt = (amtEl.value || '').trim();
        if (!RE.name.test(name)) { showToast('Name: only letters and spaces (2–50 chars).', 'error'); nameEl.focus(); return false; }
        if (!RE.phone.test(phone)) { showToast('Phone must be exactly 10 digits.', 'error'); phoneEl.focus(); return false; }
        if (!RE.email.test(email)) { showToast('Enter a valid email address.', 'error'); emailEl.focus(); return false; }
        if (amt !== '' && !RE.amountInt.test(amt)) { showToast('Amount should contain digits only.', 'error'); amtEl.focus(); return false; }
        return true;
    };
}


/* =================== CONFIG + ENDPOINTS =================== */
const base = (window.config?.base_url ? String(window.config.base_url) : '').replace(/\/+$/, '');
const API_ROOT = base ? `${base}/api` : '/api';
const API_CUSTOMERS = `${API_ROOT}/customers`;
const API_APPTS = `${API_ROOT}/appointments`;

/* =================== FETCH HELPERS =================== */
async function getJson(url) {
    const res = await fetch(url);
    const txt = await res.text();
    let data = null; try { data = txt ? JSON.parse(txt) : null; } catch { data = txt; }
    if (!res.ok) {
        const msg = (data && (data.Message || data.message || data.error)) || txt || `${res.status} ${res.statusText}`;
        throw new Error(msg);
    }
    return data;
}
async function sendJson(url, method, bodyObj) {
    const res = await fetch(url, { method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(bodyObj) });
    const txt = await res.text();
    let data = null; try { data = txt ? JSON.parse(txt) : null; } catch { data = txt; }
    if (!res.ok) {
        const msg = (data && (data.Message || data.message || data.error)) || txt || `${res.status} ${res.statusText}`;
        throw new Error(msg);
    }
    return data;
}

async function delJson(url) {
    const res = await fetch(url, { method: 'DELETE' });
    const txt = await res.text().catch(() => '');
    if (!res.ok) throw new Error(txt || `Delete failed: ${res.status} ${res.statusText}`);
    return true;
}


/* =================== DATE HELPERS =================== */
function toYMDLocal(d) { const p = v => String(v).padStart(2, '0'); return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`; }
function parseDateAny(v) {
    if (!v && v !== 0) return null;
    if (v instanceof Date) return v;
    if (typeof v === 'string' && /\/Date\((\d+)\)\//.test(v)) { const ms = Number(RegExp.$1); if (!Number.isNaN(ms)) return new Date(ms); }
    if (typeof v === 'number') return new Date(v);
    const t = new Date(v); return isNaN(t.getTime()) ? null : t;
}
/** Normalizes "dd-MM-yyyy" / "dd - MM - yyyy" / "yyyy-MM-dd" to yyyy-MM-dd */
function normalizeDateForApi(raw) {
    if (!raw) return toYMDLocal(new Date());
    const s = String(raw).trim();
    if (/^\d{4}-\d{2}-\d{2}$/.test(s)) return s;
    const compact = s.replace(/\s+/g, '').replace(/[./]/g, '-');
    const m1 = /^(\d{2})-(\d{2})-(\d{4})$/.exec(compact);
    if (m1) return `${m1[3]}-${m1[2]}-${m1[1]}`;
    const d = new Date(s);
    return isNaN(d.getTime()) ? toYMDLocal(new Date()) : toYMDLocal(d);
}

function firstNonEmpty(...vals) {
    for (const v of vals) {
        const s = (v ?? '').toString().trim();
        if (s) return s;
    }
    return '';
}
function toHHMM(t) {
    const d = parseDateAny(t);
    if (d) {
        const h = String(d.getHours()).padStart(2, '0');
        const m = String(d.getMinutes()).padStart(2, '0');
        return `${h}:${m}`;
    }
    const s = String(t || '');
    const m = s.match(/^(\d{2}):(\d{2})/);
    return m ? `${m[1]}:${m[2]}` : '';
}
function escapeHtml(text) {
    if (typeof text !== 'string') return text ?? '';
    const map = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#039;' };
    return text.replace(/[&<>"']/g, m => map[m]);
}

/* =================== STATE =================== */
let customerData = [];
let currentPage = 1;
let pageSize = 10;
let walkinsBootstrapped = false;
let walkinsCache = {}; // { [appointmentId]: rowFromList }

/* =================== INIT =================== */
document.addEventListener('DOMContentLoaded', () => {
    // Customers page boot
    fetchCustomers();
    setupCustomerEvents();

    // Seed walk-ins date to today (load when tab opened)
    const walkinDateEl = document.getElementById('walkinDate');
    if (walkinDateEl) walkinDateEl.value = walkinDateEl.value || toYMDLocal(new Date());

    // Tabs
    initTabs();
});

/* =================== TABS (with Walk-ins bootstrap) =================== */
function initTabs() {
    const tabButtons = Array.from(document.querySelectorAll('.tab-btn'));
    const tabPanels = Array.from(document.querySelectorAll('.tab-content'));

    function openTab(id) {
        tabButtons.forEach(b => {
            const isActive = b.dataset.tab === id;
            b.classList.toggle('active', isActive);
            b.setAttribute('aria-selected', String(isActive));
            b.tabIndex = isActive ? 0 : -1;
        });
        tabPanels.forEach(p => {
            const isActive = p.id === id;
            p.classList.toggle('active', isActive);
            p.hidden = !isActive;
        });

        if (id === 'walkinsTab') bootstrapWalkinsTab();
    }

    tabButtons.forEach(btn => {
        btn.addEventListener('click', (e) => {
            e.preventDefault();
            const id = btn.dataset.tab;
            if (id) openTab(id);
        });
    });

    const initiallyActiveBtn = tabButtons.find(b => b.classList.contains('active')) || tabButtons[0];
    openTab(initiallyActiveBtn ? initiallyActiveBtn.dataset.tab : 'clientsTab');
}

/* =================== WALK-INS BOOTSTRAP (runs once) =================== */
function bootstrapWalkinsTab() {
    if (walkinsBootstrapped) return;

    const walkinDateEl = document.getElementById('walkinDate');
    const reloadBtn = document.getElementById('reloadWalkins');

    // First load
    loadWalkins(normalizeDateForApi(walkinDateEl?.value || toYMDLocal(new Date())));

    // Change listeners
    if (walkinDateEl) {
        walkinDateEl.addEventListener('change', () => {
            loadWalkins(normalizeDateForApi(walkinDateEl.value || toYMDLocal(new Date())));
        });
    }
    if (reloadBtn) {
        reloadBtn.addEventListener('click', () => {
            const raw = document.getElementById('walkinDate')?.value || toYMDLocal(new Date());
            loadWalkins(normalizeDateForApi(raw));
        });
    }

    walkinsBootstrapped = true;
}
window.bootstrapWalkinsTab = bootstrapWalkinsTab;

/* =================== CUSTOMERS: FETCH =================== */
async function fetchCustomers() {
    try {
        const data = await getJson(`${API_CUSTOMERS}`);
        customerData = (data || []).map(c => ({
            id: c.CustomerId ?? '-',
            name: c.FullName ?? '-',
            phone: c.PhoneNumber ?? '-',
            email: c.Email ?? '-',
            gender: c.Gender ?? '-',
            lastVisit: (() => { const d = parseDateAny(c.LastVisitDate); return d ? toYMDLocal(d) : '-'; })(),
            amount: Number(c.AmountSpent ?? 0),
            status: c.Status ?? '-',
            membership: c.IsMember ? 'Premium' : 'Regular',
        }));
        currentPage = 1;
        renderCustomerTable();
        updateStats();
    } catch (err) {
        console.error('Error fetching customers:', err);
        showToast('Unable to fetch customers', 'error');
    }
}

/* =================== CUSTOMERS: RENDER =================== */
function getFiltered() {
    const search = (document.getElementById('clientSearch')?.value || '').toLowerCase();
    const filter = document.getElementById('membershipFilter')?.value || 'all';
    return customerData.filter(c =>
        ((c.name?.toLowerCase().includes(search)) || (c.phone?.includes(search)) || (c.email?.toLowerCase().includes(search))) &&
        (filter === 'all' || c.membership === filter)
    );
}

function renderCustomerTable() {
    const tbody = document.getElementById('clientsTableBody');
    if (!tbody) return;
    tbody.innerHTML = '';

    const filtered = getFiltered();
    const totalPages = Math.max(1, Math.ceil(filtered.length / pageSize));
    if (currentPage > totalPages) currentPage = totalPages;

    const start = (currentPage - 1) * pageSize;
    const pageData = filtered.slice(start, start + pageSize);

    pageData.forEach(c => {
        const row = document.createElement('tr');
        row.dataset.clientId = c.id;
        row.innerHTML = `
      <td>${escapeHtml(c.name)}</td>
      <td>${escapeHtml(c.phone)}</td>
      <td>${escapeHtml(c.email)}</td>
      <td>${c.lastVisit}</td>
      <td>${c.amount}</td>
      <td>${c.status}</td>
      <td>
        <button class="btn btn-view"  onclick="viewCustomer('${c.id}')"><i class="fas fa-eye"></i></button>
        <button class="btn btn-edit"  onclick="editCustomer('${c.id}')"><i class="fas fa-edit"></i></button>
        <button class="btn btn-danger" onclick="deleteCustomer('${c.id}')"><i class="fas fa-trash"></i></button>
      </td>`;
        tbody.appendChild(row);
    });

    const indicator = document.getElementById('pageIndicator');
    if (indicator) indicator.innerText = `Page ${currentPage} of ${totalPages}`;

    const prev = document.getElementById('prevPage');
    const next = document.getElementById('nextPage');
    if (prev) prev.disabled = currentPage <= 1;
    if (next) next.disabled = currentPage >= totalPages;
}

function updateStats() {
    const setTxt = (id, v) => { const el = document.getElementById(id); if (el) el.textContent = v; };
    setTxt('totalClients', customerData.length);
    setTxt('premiumMembers', customerData.filter(c => c.membership === 'Premium').length);
    setTxt('maleClients', customerData.filter(c => c.gender === 'Male').length);
    setTxt('femaleClients', customerData.filter(c => c.gender === 'Female').length);
}

/* =================== CUSTOMERS: EVENTS =================== */
function setupCustomerEvents() {
    const debounce = (fn, ms = 200) => { let t; return (...a) => { clearTimeout(t); t = setTimeout(() => fn(...a), ms); }; };

    document.getElementById('clientSearch')?.addEventListener('input', debounce(() => { currentPage = 1; renderCustomerTable(); }, 150));
    document.getElementById('membershipFilter')?.addEventListener('change', () => { currentPage = 1; renderCustomerTable(); });

    document.getElementById('prevPage')?.addEventListener('click', () => {
        const totalPages = Math.max(1, Math.ceil(getFiltered().length / pageSize));
        if (currentPage > 1) { currentPage--; renderCustomerTable(); }
    });
    document.getElementById('nextPage')?.addEventListener('click', () => {
        const totalPages = Math.max(1, Math.ceil(getFiltered().length / pageSize));
        if (currentPage < totalPages) { currentPage++; renderCustomerTable(); }
    });

    document.getElementById('exportCSV')?.addEventListener('click', exportToCSV);
    document.getElementById('addButton')?.addEventListener('click', () => openCustomerForm());
}

/* =================== EXPORT (filtered) =================== */
function exportToCSV() {
    const filtered = getFiltered();
    const rows = [
        ['Name', 'Phone', 'Email', 'Last Visit', 'Amount', 'Status', 'Membership'],
        ...filtered.map(c => [c.name, c.phone, c.email, c.lastVisit, c.amount, c.status, c.membership]),
    ];
    const esc = v => `"${String(v ?? '').replace(/"/g, '""')}"`;
    const csv = rows.map(r => r.map(esc).join(',')).join('\n');
    const blob = new Blob(["\uFEFF" + csv], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = 'clients.csv'; a.click();
    URL.revokeObjectURL(url);
}

/* =================== CUSTOMERS: CRUD UI =================== */
function viewCustomer(id) {
    const c = customerData.find(x => String(x.id) === String(id));
    if (!c) return;
    const html = `
    <p><b>Name:</b> ${escapeHtml(c.name)}</p>
    <p><b>Phone:</b> ${escapeHtml(c.phone)}</p>
    <p><b>Email:</b> ${escapeHtml(c.email)}</p>
    <p><b>Gender:</b> ${escapeHtml(c.gender)}</p>
    <p><b>Membership:</b> ${c.membership}</p>
    <p><b>Amount Spent:</b> ₹${c.amount}</p>
    <p><b>Status:</b> ${c.status}</p>`;
    showModal('Customer Details', html);
}

async function deleteCustomer(id) {
    if (!confirm('Are you sure you want to delete this customer?')) return;
    try {
        await delJson(`${API_CUSTOMERS}/${id}`);
        showToast('Customer deleted!', 'success');
        fetchCustomers();
    } catch (e) {
        showToast('Error deleting customer', 'error');
    }
}

function openCustomerForm(c = null) {
    const isEdit = !!c;
    const formHtml = `
  <form id="customerForm" novalidate>
    <div class="modal-form-group">
      <label>Name *</label>
      <input type="text" name="name" value="${isEdit ? escapeHtml(c.name) : ''}" required />
    </div>
    <div class="modal-form-group">
      <label>Phone *</label>
      <input type="text" name="phone" value="${isEdit ? escapeHtml(c.phone) : ''}" required inputmode="numeric" />
    </div>
    <div class="modal-form-group">
      <label>Email *</label>
      <input type="text" name="email" value="${isEdit ? escapeHtml(c.email) : ''}" required />
    </div>
    <div class="modal-form-group">
      <label>Gender *</label>
      <select name="gender" required>
        <option value="">-- Select Gender --</option>
        <option value="Male"   ${isEdit && c.gender === 'Male' ? 'selected' : ''}>Male</option>
        <option value="Female" ${isEdit && c.gender === 'Female' ? 'selected' : ''}>Female</option>
        <option value="Other"  ${isEdit && c.gender === 'Other' ? 'selected' : ''}>Other</option>
      </select>
    </div>
    <div class="modal-form-group">
      <label>Membership *</label>
      <select name="membership" required>
        <option value="Regular" ${isEdit && c.membership === 'Regular' ? 'selected' : ''}>Regular</option>
        <option value="Premium" ${isEdit && c.membership === 'Premium' ? 'selected' : ''}>Premium</option>
      </select>
    </div>
    <div class="modal-form-group">
      <label>Status *</label>
      <select name="status" required>
        <option value="Active"   ${isEdit && c.status === 'Active' ? 'selected' : ''}>Active</option>
        <option value="Inactive" ${isEdit && c.status === 'Inactive' ? 'selected' : ''}>Inactive</option>
      </select>
    </div>
    <div class="modal-form-group">
      <label>Amount Spent</label>
      <input type="text" name="amount" value="${isEdit ? c.amount : 0}" inputmode="numeric" />
    </div>
    <div class="modal-actions">
      <button type="button" class="btn" onclick="closeModal()">Cancel</button>
      <button type="submit" class="btn btn-primary">Save</button>
    </div>
  </form>`;
    showModal(isEdit ? 'Edit Customer' : 'Add Customer', formHtml);

    const form = document.getElementById('customerForm');
    const validate = attachCustomerFormValidation(form);

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        e.stopPropagation();
        if (!validate()) return;

        const fd = new FormData(form);
        const amtNum = Number(fd.get('amount') || 0);

        // Align with backend DTO + include Salon/Branch
        const payload = {
            FullName: (fd.get('name') || '').trim(),
            PhoneNumber: (fd.get('phone') || '').trim(),
            Email: (fd.get('email') || '').trim(),
            Gender: (fd.get('gender') || '').trim(),
            IsMember: (fd.get('membership') || 'Regular') === 'Premium',
            Status: (fd.get('status') || 'Active').trim(),
            AmountSpent: amtNum,
            SalonId: window.config?.salon_id ?? null,
            BranchId: window.config?.branch_id ?? null
        };

        const url = isEdit ? `${API_CUSTOMERS}/${c.id}` : `${API_CUSTOMERS}`;
        const method = isEdit ? 'PUT' : 'POST';

        try {
            // Optional duplicate phone guard (best-effort)
            if (!isEdit && payload.PhoneNumber) {
                try {
                    const existing = await getJson(`${API_CUSTOMERS}?phone=${encodeURIComponent(payload.PhoneNumber)}`);
                    if (Array.isArray(existing) && existing.length) {
                        showToast('This phone number already exists.', 'error');
                        return;
                    }
                } catch { /* ignore if API doesn’t support this filter */ }
            }

            await sendJson(url, method, payload);
            showToast('Customer saved!', 'success');
            fetchCustomers();
            closeModal();
        } catch (err) {
            showToast(err.message || 'Error saving customer', 'error');
        }
    }, { once: true });
}

function editCustomer(id) {
    const c = customerData.find(x => String(x.id) === String(id));
    if (!c) { showToast('Client not found', 'error'); return; }
    openCustomerForm(c);
}

/* =================== WALK-INS =================== */
function getCurrentWalkinsDateISO() {
    const raw = document.getElementById('walkinDate')?.value || toYMDLocal(new Date());
    return normalizeDateForApi(raw);
}
async function loadWalkins(rawDate) {
    const dateISO = normalizeDateForApi(rawDate || getCurrentWalkinsDateISO());
    const tbody = document.getElementById('walkinsTableBody');
    if (tbody) tbody.innerHTML = `<tr><td colspan="8" style="text-align:center;color:#64748b;">Loading…</td></tr>`;

    try {
        const all = await getJson(`${API_APPTS}/day?date=${encodeURIComponent(dateISO)}`);
        const items = (Array.isArray(all) ? all : []).filter(isWalkIn);
        renderWalkins(items);
    } catch (e) {
        if (tbody)
            tbody.innerHTML = `<tr><td colspan="8" style="text-align:center;color:#ef4444;">Failed to load walk-ins (${escapeHtml(e.message || '')})</td></tr>`;
    }
}
function isWalkIn(a) {
    const type = String(a.Type || a.AppointmentType || '').toLowerCase();
    const status = String(a.Status || '').toLowerCase();
    return a.IsWalkIn === true || type.includes('walk') || status === 'walk-in' || status === 'walkin';
}
function renderWalkins(items) {
    const tbody = document.getElementById('walkinsTableBody');
    if (!tbody) return;
    tbody.innerHTML = '';
    walkinsCache = {};

    if (!items.length) {
        tbody.innerHTML = `<tr><td colspan="8" style="text-align:center;color:#64748b;">No walk-in appointments.</td></tr>`;
        return;
    }

    items.sort((a, b) => (a.StartTime || '').localeCompare(b.StartTime || ''));
    const esc = t => escapeHtml(typeof t === 'string' ? t : (t ?? ''));

    items.forEach(a => {
        const id = a.AppointmentId;
        const dur = a.DurationMins || a.Duration || 60;
        if (id) walkinsCache[id] = a;
        const phone = firstNonEmpty(a.CustomerPhone, a.PhoneNumber, a.CustomerMobile, a.Phone);

        const tr = document.createElement('tr');
        tr.innerHTML = `
      <td>${esc(toHHMM(a.StartTime || ''))}</td>
      <td>${esc(a.CustomerName || '')}</td>
      <td>${esc(phone)}</td>
      <td>${esc(a.ServiceName || '')}</td>
      <td>${esc(a.StaffNames || '-')}</td>
      <td>${dur} mins</td>
      <td>${esc(a.Status || '')}</td>
      <td>
        <button class="btn btn-edit" aria-label="Edit" onclick="editWalkin('${esc(id)}')"><i class="fas fa-pen"></i></button>
        <button class="btn btn-danger" aria-label="Delete" onclick="deleteWalkin('${esc(id)}')"><i class="fas fa-trash"></i></button>
      </td>`;
        tbody.appendChild(tr);
    });
}
async function editWalkin(appointmentId) {
    const cached = walkinsCache[appointmentId] || {};

    const preName = firstNonEmpty(cached.CustomerName, cached.Name);
    const prePhone = firstNonEmpty(cached.CustomerPhone, cached.PhoneNumber, cached.CustomerMobile, cached.Phone);
    const preSvc = firstNonEmpty(cached.ServiceName);
    const preStaff = firstNonEmpty(cached.StaffNames, cached.StaffName);
    const preTime = toHHMM(cached.StartTime || '');
    const preStat = firstNonEmpty(cached.Status, 'Pending');
    const preReq = firstNonEmpty(cached.SpecialRequests, '');

    const formHtml = `
    <form id="walkinForm" novalidate>
      <div class="modal-form-group"><label>Customer Name *</label><input type="text" name="customerName" value="${escapeHtml(preName)}" required /></div>
      <div class="modal-form-group"><label>Phone *</label><input type="text" name="customerPhone" value="${escapeHtml(prePhone)}" required inputmode="numeric" /></div>
      <div class="modal-form-group"><label>Service Name *</label><input type="text" name="serviceName" value="${escapeHtml(preSvc)}" required /></div>
      <div class="modal-form-group"><label>Staff Name *</label><input type="text" name="staffName" value="${escapeHtml(preStaff)}" required /></div>
      <div class="modal-form-group"><label>Start Time *</label><input type="time" name="startTime" value="${escapeHtml(preTime)}" required /></div>
      <div class="modal-form-group">
        <label>Status *</label>
        <select name="status" required>
          <option value="Pending"   ${preStat === 'Pending' ? 'selected' : ''}>Pending</option>
          <option value="Completed" ${preStat === 'Completed' ? 'selected' : ''}>Completed</option>
          <option value="Cancelled" ${preStat === 'Cancelled' ? 'selected' : ''}>Cancelled</option>
        </select>
      </div>
      <div class="modal-form-group"><label>Special Requests</label><textarea name="specialRequests">${escapeHtml(preReq)}</textarea></div>
      <input type="hidden" name="appointmentId" value="${escapeHtml(appointmentId)}" />
      <div class="modal-actions">
        <button type="button" class="btn" onclick="closeModal()">Cancel</button>
        <button type="submit" class="btn btn-primary">Save</button>
      </div>
    </form>`;
    showModal('Edit Walk-in Appointment', formHtml);

    try {
        const w = await getJson(`${API_APPTS}/${appointmentId}`);
        const form = document.getElementById('walkinForm');
        if (form) {
            form.elements.customerName.value = firstNonEmpty(w.CustomerName, w.Name, form.elements.customerName.value);
            form.elements.customerPhone.value = firstNonEmpty(w.CustomerPhone, w.PhoneNumber, w.CustomerMobile, w.Phone, form.elements.customerPhone.value);
            form.elements.startTime.value = firstNonEmpty(toHHMM(w.StartTime), form.elements.startTime.value);
            form.elements.status.value = firstNonEmpty(w.Status, form.elements.status.value);
            const sr = form.elements.specialRequests; if (sr) sr.value = firstNonEmpty(w.SpecialRequests, sr.value);
        }
    } catch { /* use cached values if fetching fails */ }

    const form = document.getElementById('walkinForm');
    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        const fd = new FormData(form);
        const payload = {
            CustomerName: (fd.get('customerName') || '').trim(),
            CustomerPhone: (fd.get('customerPhone') || '').trim(),
            PreferredTime: (fd.get('startTime') || '').trim(), // HH:mm
            Status: (fd.get('status') || '').trim(),
            AppointmentType: 'Walk-in',
            SpecialRequests: (fd.get('specialRequests') || '').trim(),
        };

        try {
            await sendJson(`${API_APPTS}/${appointmentId}`, 'PATCH', payload);
            showToast('Walk-in appointment updated!', 'success');
            loadWalkins(getCurrentWalkinsDateISO());
            closeModal();
        } catch (err) {
            showToast(err.message || 'Error updating walk-in appointment', 'error');
        }
    }, { once: true });
}

async function deleteWalkin(appointmentId) {
    if (!confirm('Are you sure you want to delete this walk-in appointment?')) return;
    try {
        await delJson(`${API_APPTS}/${appointmentId}`);
        showToast('Walk-in appointment deleted!', 'success');
        loadWalkins(getCurrentWalkinsDateISO());
    } catch (err) {
        showToast(err.message || 'Error deleting walk-in appointment', 'error');
    }
}
window.editWalkin = editWalkin;

/* =================== MODAL / TOAST / UTILS =================== */
function showModal(title, content) {
    const overlay = document.getElementById('modalOverlay');
    if (!overlay) return alert(title + '\n\n' + content);
    overlay.innerHTML = `<div class="modal-box">
    <button class="modal-close" onclick="closeModal()" aria-label="Close">&times;</button>
    <h3>${title}</h3>${content}
  </div>`;
    overlay.classList.add('active');
    document.body.style.overflow = 'hidden';
}
function closeModal() {
    const overlay = document.getElementById('modalOverlay');
    if (!overlay) return;
    overlay.classList.remove('active');
    overlay.innerHTML = ''; // cleanup injected content
    document.body.style.overflow = '';
}
function showToast(msg, type = 'info') {
    const toast = document.getElementById('toast');
    if (!toast) return alert(`${type.toUpperCase()}: ${msg}`);
    toast.textContent = `${type.toUpperCase()}: ${msg}`;
    toast.className = 'toast show';
    setTimeout(() => { toast.className = 'toast'; }, 3000);
}
window.closeModal = closeModal; // ensure global for onclick
