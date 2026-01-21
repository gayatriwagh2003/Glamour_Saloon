//(function () {
//    'use strict';

//    /* ==== SINGLETON GUARD (prevents double wiring) ==== */
//    if (window._APPT_CALENDAR_WIRED_) return;
//    window._APPT_CALENDAR_WIRED_ = true;

//    /* =============== DATE HELPERS (LOCAL-SAFE) =============== */
//    const pad = v => String(v).padStart(2, '0');
//    // Format a Date (local) to yyyy-mm-dd WITHOUT time zone shifts
//    function toYMDLocal(d) {
//        return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
//    }
//    // Parse 'yyyy-mm-dd' into a local Date (midnight local)
//    function fromYMD(ymd) {
//        if (!ymd) return null;
//        const [y, m, d] = ymd.split('-').map(Number);
//        if (!y || !m || !d) return null;
//        return new Date(y, m - 1, d, 0, 0, 0, 0);
//    }

//    /* ================== BASE URL + AUTH ================== */
//    const base = (window.config && config.base_url ? String(config.base_url) : '').replace(/\/+$/, '');
//    const API_ROOT = base ? base + '/api' : '/api';
//    const token = localStorage.getItem('token');
//    const AUTH = token ? { Authorization: 'Bearer ' + token } : {};

//    async function getJson(url) {
//        const res = await fetch(url, { headers: { ...AUTH } });
//        const txt = await res.text();
//        let data = null; try { data = txt ? JSON.parse(txt) : null } catch { data = txt }
//        if (!res.ok) throw new Error((data && (data.Message || data.message || data.error)) || (res.status + ' ' + res.statusText));
//        return data;
//    }
//    async function sendJson(url, method, body) {
//        const res = await fetch(url, { method, headers: { 'Content-Type': 'application/json', ...AUTH }, body: JSON.stringify(body) });
//        const txt = await res.text();
//        let data = null; try { data = txt ? JSON.parse(txt) : null } catch { data = txt }
//        if (!res.ok) {
//            const msg = (data && (data.Message || data.message || data.error)) || txt || `${res.status} ${res.statusText}`;
//            throw new Error(msg);

//        }
//        return data;
//    }

//    /* =================== CALENDAR STATE =================== */
//    let currentMonth, currentYear, selectedDate;
//    const monthNames = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];

//    function daysInMonth(m, y) { return new Date(y, m + 1, 0).getDate(); }
//    function firstDayOfMonth(m, y) { return new Date(y, m, 1).getDay(); }
//    function isToday(y, m, d) { const t = new Date(); return t.getFullYear() === y && t.getMonth() === m && t.getDate() === d; }
//    function formatDateToISO(year, month, day) {
//        return `${year}-${pad(month + 1)}-${pad(day)}`;
//    }
//    function toDateTime(dateISO, hhmm) {
//        const base = fromYMD(dateISO) || new Date();
//        const [hh, mm] = (hhmm || '00:00').split(':').map(Number);
//        base.setHours(hh || 0, mm || 0, 0, 0);
//        return base;
//    }
//    function fmtTime(dt) {
//        const h = dt.getHours(), m = pad(dt.getMinutes());
//        const hh = ((h + 11) % 12) + 1, ap = h >= 12 ? 'PM' : 'AM';
//        return `${hh}:${m} ${ap}`;
//    }

//    function initCurrentDate() { const today = new Date(); currentYear = today.getFullYear(); currentMonth = today.getMonth(); selectedDate = today.getDate(); }
//    function updateCalendarTitle() {
//        const el = document.getElementById('calendarTitle');
//        if (el) el.textContent = `${monthNames[currentMonth]} ${currentYear}`;
//    }

//    function generateCalendarDays() {
//        const grid = document.querySelector('.calendar-grid'); if (!grid) return;
//        while (grid.children.length > 7) grid.removeChild(grid.lastElementChild);
//        const dim = daysInMonth(currentMonth, currentYear);
//        const first = firstDayOfMonth(currentMonth, currentYear);
//        for (let i = 0; i < first; i++) grid.appendChild(Object.assign(document.createElement('div'), { className: 'calendar-day empty' }));
//        for (let d = 1; d <= dim; d++) {
//            const cell = document.createElement('div');
//            cell.className = 'calendar-day'; cell.dataset.date = d; cell.textContent = d;
//            if (isToday(currentYear, currentMonth, d)) cell.classList.add('today');
//            if (d === selectedDate) cell.classList.add('selected');
//            cell.addEventListener('click', () => selectDate(d));
//            grid.appendChild(cell);
//        }
//        const used = first + dim;
//        for (let i = 0, trailing = (7 - (used % 7)) % 7; i < trailing; i++) {
//            grid.appendChild(Object.assign(document.createElement('div'), { className: 'calendar-day empty' }));
//        }
//    }

//    function selectDate(date) {
//        document.querySelectorAll('.calendar-day').forEach(d => d.classList.remove('selected'));
//        const sel = document.querySelector(`.calendar-day[data-date="${date}"]`);
//        if (sel) sel.classList.add('selected');
//        selectedDate = date;
//        const iso = formatDateToISO(currentYear, currentMonth, date);
//        loadAppointments(iso);
//    }
//    function previousMonth() {
//        if (currentMonth === 0) { currentMonth = 11; currentYear--; } else currentMonth--;
//        const dim = daysInMonth(currentMonth, currentYear);
//        if (selectedDate > dim) selectedDate = dim;
//        updateCalendarTitle(); generateCalendarDays(); selectDate(selectedDate);
//    }
//    function nextMonth() {
//        if (currentMonth === 11) { currentMonth = 0; currentYear++; } else currentMonth++;
//        const dim = daysInMonth(currentMonth, currentYear);
//        if (selectedDate > dim) selectedDate = dim;
//        updateCalendarTitle(); generateCalendarDays(); selectDate(selectedDate);
//    }

//    window.previousMonth = previousMonth;
//    window.nextMonth = nextMonth;

//    /* =================== DROPDOWNS =================== */
//    async function populateServiceDropdown() {
//        const dd = document.getElementById('serviceType'); if (!dd) return;
//        dd.innerHTML = '<option value="">Select Service</option>';
//        try {
//            const data = await getJson(`${API_ROOT}/appointments/services`);
//            (data || []).forEach(s => {
//                const opt = document.createElement('option');
//                opt.value = s.serviceId ?? s.ServiceId ?? s.id;
//                opt.textContent = s.serviceName ?? s.ServiceName ?? s.name;
//                dd.appendChild(opt);
//            });
//        } catch (e) { console.error(e); }
//    }
//    async function populateStylistDropdown() {
//        const dd = document.getElementById('stylistName'); if (!dd) return;
//        dd.innerHTML = '<option value="">Select Stylist</option>';
//        try {
//            const data = await getJson(`${API_ROOT}/appointments/assigned-staff`);
//            (data || []).forEach(st => {
//                const opt = document.createElement('option');
//                opt.value = st.staffId ?? st.StaffId ?? st.id;
//                opt.textContent = st.name ?? st.FullName ?? st.fullName ?? '';
//                dd.appendChild(opt);
//            });
//        } catch (e) { console.error(e); }
//    }
//    function preloadDropdowns() { populateServiceDropdown(); populateStylistDropdown(); }

//    /* =================== STATUS + BADGES =================== */
//    function calculateStatus(app, dateISO) {
//        const raw = (app.Status || '').toLowerCase();
//        if (raw === 'completed') return { label: 'Completed', code: 'completed' };
//        const start = toDateTime(dateISO, app.StartTime);
//        const duration = app.DurationMins || app.Duration || 60;
//        const end = new Date(start.getTime() + duration * 60000);
//        const now = new Date();
//        if (now < start) return { label: 'Upcoming', code: 'upcoming' };
//        if (now >= start && now <= end) return { label: 'Ongoing', code: 'ongoing' };
//        return { label: 'Pending', code: 'pending' };
//    }
//    function statusBadgeClass(code) {
//        return {
//            upcoming: 'status-badge badge-upcoming',
//            ongoing: 'status-badge badge-ongoing',
//            completed: 'status-badge badge-completed',
//            pending: 'status-badge badge-pending',
//        }[code] || 'status-badge';
//    }
//    function updateTopStats(confirmedPlusCompleted, upcoming, ongoing) {
//        const c = document.querySelector('.stat-card.stat-confirmed');
//        const u = document.querySelector('.stat-card.stat-upcoming');
//        const o = document.querySelector('.stat-card.stat-ongoing');
//        if (c) c.innerHTML = `Confirmed: <b>${confirmedPlusCompleted}</b>`;
//        if (u) u.innerHTML = `Upcoming: <b>${upcoming}</b>`;
//        if (o) o.innerHTML = `Ongoing: <b>${ongoing}</b>`;

//    }
//    function escapeHtml(text) {
//        if (typeof text !== 'string') text = String(text || '');
//        const map = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#039;' };
//        return text.replace(/[&<>"']/g, m => map[m]);
//    }

//    /* =================== LOAD + RENDER APPTS =================== */
//    async function loadAppointments(dateStr, filters = {}) {
//        const list = document.getElementById('appointmentList');
//        const title = document.getElementById('selectedDateTitle');
//        if (list) list.innerHTML = 'Loading…';
//        const params = new URLSearchParams({ date: dateStr, ...filters });
//        try {
//            const data = await getJson(`${API_ROOT}/appointments/day?${params.toString()}`);
//            if (title) {
//                // Build a friendly local-only string
//                const d = fromYMD(dateStr);
//                title.textContent = `Appointments for ${d ? d.toDateString() : dateStr}`;
//            }
//            renderAppointmentList(Array.isArray(data) ? data : [], dateStr);
//        } catch (err) {
//            console.error('Failed to load appointments:', err);
//            if (list) list.innerHTML = '<p>Failed to load appointments.</p>';
//        }
//    }

//    function renderAppointmentList(appointments, dateISO) {
//        const list = document.getElementById('appointmentList'); if (!list) return;
//        list.innerHTML = '';
//        if (!appointments.length) { list.innerHTML = '<p>No appointments.</p>'; updateTopStats(0, 0, 0); return; }

//        appointments.sort((a, b) => toDateTime(dateISO, a.StartTime) - toDateTime(dateISO, b.StartTime));

//        const counts = { confirmed: 0, completed: 0, upcoming: 0, ongoing: 0 };

//        appointments.forEach(app => {
//            const st = calculateStatus(app, dateISO);
//            const statusLc = (app.Status || '').toLowerCase();
//            if (statusLc === 'confirmed') counts.confirmed++;
//            if (statusLc === 'completed') counts.completed++;
//            if (st.code === 'upcoming') counts.upcoming++;
//            if (st.code === 'ongoing') counts.ongoing++;

//            const start = toDateTime(dateISO, app.StartTime);
//            const dur = app.DurationMins || app.Duration || 60;
//            const end = new Date(start.getTime() + dur * 60000);

//            const card = document.createElement('div');
//            card.className = 'appt-card';
//            card.innerHTML = `
//        <div class="appt-head">
//          <div class="time-pill">
//            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
//              <circle cx="12" cy="12" r="9"></circle><path d="M12 7v5l3 3"></path>
//            </svg>
//            ${fmtTime(start)}
//          </div>
//          <span class="${statusBadgeClass(st.code)} act-invoice"
//                data-id="${app.AppointmentId}"
//                data-status="${st.code}"
//                title="${st.code === 'completed' ? 'View Invoice' : 'Invoice available after completion'}">
//            ${st.label}
//          </span>
//        </div>
//        <div class="appt-body">
//          <div class="appt-row">
//            <h5 style="margin:0">${escapeHtml(app.CustomerName || '')}</h5>
//          </div>
//          <p class="appt-sub"><strong>Phone:</strong> ${escapeHtml(app.CustomerPhone || 'N/A')}</p>
//          <p class="appt-sub"><strong>Service:</strong> ${escapeHtml(app.ServiceName || '-')}</p>
//          <p class="appt-sub"><strong>Staff:</strong> ${escapeHtml(app.StaffNames || '-')}</p>
//          <p class="appt-sub"><strong>Type:</strong> ${escapeHtml(app.Type || '-')}</p>
//          <p class="appt-sub"><strong>Duration:</strong> ${dur} mins • ends ${fmtTime(end)}</p>
//        </div>
//        <div class="appt-actions">...</div>
//      `;
//            list.appendChild(card);
//        });

//        updateTopStats(counts.confirmed + counts.completed, counts.upcoming, counts.ongoing);
//    }

//    /* =================== RESCHEDULE (guarded) =================== */
//    document.addEventListener('DOMContentLoaded', () => {
//        const form = document.getElementById('rescheduleForm');
//        if (!form || form.__wired) return;
//        form.__wired = true;

//        form.addEventListener('submit', async (e) => {
//            e.preventDefault();
//            const id = document.getElementById('rescheduleApptId').value;
//            const d = document.getElementById('rescheduleDate').value; // yyyy-mm-dd
//            const t = document.getElementById('rescheduleTime').value; // HH:mm
//            const sid = document.getElementById('rescheduleStaff')?.value || null;

//            try {
//                await sendJson(
//                    `${API_ROOT}/appointments/${id}/reschedule`,
//                    'PUT',
//                    { BookingDate: d, PreferredTime: t, AssignedStaffId: sid }
//                );
//                closeModal('rescheduleModal');
//                loadAppointments(d);
//            } catch (err) {
//                alert(`Reschedule failed\n${err.message || err}`);
//            }
//        });
//    });

//    /* =================== CREATE / UPDATE =================== */
//    function collectSelectedServices(serviceId, staffId) {
//        return Array.from(document.querySelectorAll('.subservice-checkbox:checked')).map(cb => ({
//            ServiceId: serviceId,
//            SubServiceId: cb.value,
//            AssignedStaffId: staffId,
//            Price: parseFloat(cb.dataset.price),
//            DurationMins: parseInt(cb.dataset.duration) || 30
//        }));
//    }
//    async function createAppointment(data) {
//        const selected = collectSelectedServices(data.serviceType, data.stylistName);

//        const payload = {
//            CustomerName: data.customerName || 'Walk-in Customer',
//            CustomerPhone: data.customerPhone || '0000000000',
//            BookingDate: data.appointmentDate,
//            PreferredTime: data.appointmentTime,
//            FullAmount: parseFloat(document.getElementById('fullAmount').value || 0),
//            TokenAmount: 0,
//            Status: data.appointmentType === 'walk-in' ? 'Walk-in' : 'Pending',

//            // NEW – ensure backend saves type
//            Type: data.appointmentType === 'walk-in' ? 'Walk-in' : 'Online',
//            AppointmentType: data.appointmentType === 'walk-in' ? 'Walk-in' : 'Online',

//            SelectedServices: selected
//        };

//        await sendJson(`${API_ROOT}/appointments`, 'POST', payload);
//        alert('✅ Appointment created successfully!');
//    }

//    async function updateAppointment(id, data) {
//        const selected = collectSelectedServices(data.serviceType, data.stylistName);

//        const payload = {
//            CustomerName: data.customerName || 'Walk-in Customer',
//            CustomerPhone: data.customerPhone || '0000000000',
//            BookingDate: data.appointmentDate,
//            PreferredTime: data.appointmentTime,
//            Status: data.appointmentType === 'walk-in' ? 'Walk-in' : (data.appointmentType || null),

//            // NEW – keep type consistent after updates
//            Type: data.appointmentType
//                ? (data.appointmentType === 'walk-in' ? 'Walk-in' : 'Online')
//                : undefined,
//            AppointmentType: data.appointmentType
//                ? (data.appointmentType === 'walk-in' ? 'Walk-in' : 'Online')
//                : undefined,

//            SelectedServices: selected.length ? selected : null
//        };

//        await sendJson(`${API_ROOT}/appointments/${id}`, 'PUT', payload);
//        alert('✅ Appointment updated successfully!');
//    }


//    /* =================== FILTER MODAL =================== */
//    function openFilterModal() { const m = document.getElementById('filterModal'); if (m) { m.style.display = 'flex'; document.body.style.overflow = 'hidden'; loadFilterOptions(); } }
//    function closeFilterModal() { const m = document.getElementById('filterModal'); if (m) { m.style.display = 'none'; document.body.style.overflow = ''; } }
//    async function loadFilterOptions() {
//        const stylistDropdown = document.getElementById('stylistFilter');
//        const serviceDropdown = document.getElementById('serviceFilter');
//        if (stylistDropdown) stylistDropdown.innerHTML = '<option value="">All Stylists</option>';
//        if (serviceDropdown) serviceDropdown.innerHTML = '<option value="">All Services</option>';
//        try {
//            const stylists = await getJson(`${API_ROOT}/appointments/assigned-staff`);
//            (stylists || []).forEach(s => {
//                const o = document.createElement('option');
//                o.value = s.staffId ?? s.StaffId ?? s.id;
//                o.textContent = s.name ?? s.FullName ?? '';
//                stylistDropdown.appendChild(o);
//            });
//            const services = await getJson(`${API_ROOT}/appointments/services`);
//            (services || []).forEach(s => {
//                const o = document.createElement('option');
//                o.value = s.serviceId ?? s.ServiceId ?? s.id;
//                o.textContent = s.serviceName ?? s.ServiceName ?? '';
//                serviceDropdown.appendChild(o);
//            });
//        } catch (e) { console.error(e); }
//    }
//    function applyFilters() {
//        const stylistId = document.getElementById('stylistFilter').value;
//        const serviceId = document.getElementById('serviceFilter').value;
//        const type = document.getElementById('typeFilter').value;
//        const filters = {};
//        if (stylistId) filters.stylist = stylistId;
//        if (serviceId) filters.service = serviceId;
//        if (type) filters.type = type;
//        const iso = formatDateToISO(currentYear, currentMonth, selectedDate);
//        loadAppointments(iso, filters);
//        closeFilterModal();
//    }
//    function clearFilters() {
//        document.getElementById('stylistFilter').value = '';
//        document.getElementById('serviceFilter').value = '';
//        document.getElementById('typeFilter').value = '';
//        const iso = formatDateToISO(currentYear, currentMonth, selectedDate);
//        loadAppointments(iso);
//    }
//    window.openFilterModal = openFilterModal;
//    window.closeFilterModal = closeFilterModal;
//    window.applyFilters = applyFilters;
//    window.clearFilters = clearFilters;

//    /* = SERVICE → SUBSERVICES + TOTAL (with local date fill) = */
//    document.addEventListener('DOMContentLoaded', () => {
//        document.getElementById('serviceType')?.addEventListener('change', async (e) => {
//            const serviceId = e.target.value;
//            const list = document.getElementById('subservices-list');
//            const box = document.getElementById('subservices-container');
//            const totalEl = document.getElementById('fullAmount');
//            list.innerHTML = ''; totalEl.value = ''; box.style.display = 'none';
//            if (!serviceId) return;
//            try {
//                const subs = await getJson(`${API_ROOT}/appointments/byservice/${encodeURIComponent(serviceId)}`);
//                if (!Array.isArray(subs) || !subs.length) return;
//                subs.forEach(sub => {
//                    const id = `sub_${sub.SubServiceId}`;
//                    const wrap = document.createElement('div'); wrap.className = 'checkbox-item';
//                    wrap.innerHTML = `
//            <label for="${id}">
//              <input id="${id}" type="checkbox" class="subservice-checkbox"
//                     value="${sub.SubServiceId}" data-price="${sub.Price}" data-duration="${sub.DurationMins || 30}" />
//              ${escapeHtml(sub.SubServiceName)} (₹${sub.Price})
//            </label>`;
//                    list.appendChild(wrap);
//                });
//                const recalc = () => { let total = 0; document.querySelectorAll('.subservice-checkbox:checked').forEach(cb => total += parseFloat(cb.dataset.price || 0)); totalEl.value = total.toFixed(2); };
//                list.addEventListener('change', recalc);
//                box.style.display = 'block';
//            } catch (err) { console.error('Error loading subservices:', err); }
//        });

//        const form = document.getElementById('addAppointmentForm');
//        if (form) {
//            form.addEventListener('submit', async (e) => {
//                e.preventDefault();
//                const mode = form.dataset.mode || 'create';
//                const editId = form.dataset.editId;
//                const data = {
//                    customerName: document.getElementById('customerName').value.trim(),
//                    customerPhone: document.getElementById('customerPhone').value.trim(),
//                    serviceType: document.getElementById('serviceType').value,
//                    stylistName: document.getElementById('stylistName').value,
//                    appointmentDate: document.getElementById('appointmentDate').value,  // yyyy-mm-dd
//                    appointmentTime: document.getElementById('appointmentTime').value,  // HH:mm
//                    appointmentType: document.getElementById('appointmentType').value
//                };
//                try {
//                    if (mode === 'edit' && editId) {
//                        await updateAppointment(editId, data);
//                        closeAddAppointmentModal();
//                        loadAppointments(data.appointmentDate);
//                        delete form.dataset.mode; delete form.dataset.editId;
//                    } else {
//                        await createAppointment(data);
//                    }
//                } catch (err) { alert(err.message || 'Failed to save'); }
//            }, { capture: true });
//        }

//        document.getElementById('dueCard')?.addEventListener('click', openDuePage);
//    });

//    /* =================== PAGE SWITCH / MODALS =================== */
//    function openModal(id) { const m = document.getElementById(id); if (m) { m.classList.add('open'); m.style.display = 'block'; } }
//    function closeModal(id) { const m = document.getElementById(id); if (m) { m.classList.remove('open'); m.style.display = 'none'; } }
//    function showPage(pageId) {
//        document.querySelectorAll('.page').forEach(p => p.style.display = 'none');
//        const el = document.getElementById(pageId); if (el) el.style.display = 'block';
//    }
//    function openDuePage() { showPage('due-management-page'); loadDues(); }
//    function goBackToCalendar() { showPage('calendar-page'); }
//    function openAddDueModal() { openModal('addDueModal'); }
//    function closeAddDueModal() { closeModal('addDueModal'); }
//    function openDueFilterModal() { openModal('dueFilterModal'); }
//    function closeDueFilterModal() { closeModal('dueFilterModal'); }
//    function openSalesModal() { openModal('salesModal'); }
//    function closeSalesModal() { closeModal('salesModal'); }
//    function openAddAppointmentModal(date = null) {
//        const modal = document.getElementById('addAppointmentModal'); if (!modal) return;
//        modal.style.display = 'flex'; document.body.style.overflow = 'hidden';
//        const form = document.getElementById('addAppointmentForm');
//        form?.reset();
//        const list = document.getElementById('subservices-list'); if (list) list.innerHTML = '';
//        const box = document.getElementById('subservices-container'); if (box) box.style.display = 'none';
//        const amt = document.getElementById('fullAmount'); if (amt) amt.value = '';
//        if (date) document.getElementById('appointmentDate').value = formatDateToISO(currentYear, currentMonth, date);
//    }
//    function closeAddAppointmentModal() {
//        const modal = document.getElementById('addAppointmentModal'); if (!modal) return;
//        modal.style.display = 'none'; document.body.style.overflow = '';
//        const form = document.getElementById('addAppointmentForm');
//        if (form) { delete form.dataset.mode; delete form.dataset.editId; }
//    }
//    async function openRescheduleModal(appointmentId) {
//        const modal = document.getElementById('rescheduleModal');
//        if (!modal) return;

//        try {
//            // Fetch appointment details by ID
//            const appointment = await getJson(`${API_ROOT}/appointments/${appointmentId}`);

//            // Populate modal fields with fetched data
//            document.getElementById('rescheduleCustomerName').value = appointment.CustomerName;
//            document.getElementById('rescheduleCustomerPhone').value = appointment.CustomerPhone;
//            document.getElementById('rescheduleService').value = appointment.ServiceId;  // Set selected service
//            document.getElementById('rescheduleDate').value = appointment.BookingDate || '';
//            document.getElementById('rescheduleTime').value = appointment.PreferredTime || '';

//            // Populate the service dropdown with available services
//            await populateRescheduleServiceDropdown();

//            // Optionally, populate the Staff dropdown with the assigned staff for the appointment
//            populateRescheduleStaffDropdown(appointment.AssignedStaffId);

//            // Open the modal
//            openModal('rescheduleModal');
//        } catch (err) {
//            console.error('Failed to fetch appointment details:', err);
//            alert('Failed to load appointment details.');
//        }
//    }
//    function closeRescheduleModal() { closeModal('rescheduleModal'); }

//    window.openAddAppointmentModal = openAddAppointmentModal;
//    window.closeAddAppointmentModal = closeAddAppointmentModal;
//    window.openFilterModal = openFilterModal;
//    window.closeFilterModal = closeFilterModal;
//    window.applyFilters = applyFilters;
//    window.clearFilters = clearFilters;
//    window.openDueFilterModal = openDueFilterModal;
//    window.closeDueFilterModal = closeDueFilterModal;
//    window.openSalesModal = openSalesModal;
//    window.closeSalesModal = closeSalesModal;
//    window.openAddDueModal = openAddDueModal;
//    window.closeAddDueModal = closeAddDueModal;
//    window.goBackToCalendar = goBackToCalendar;
//    window.openRescheduleModal = openRescheduleModal;
//    window.closeRescheduleModal = closeRescheduleModal;

//    // close any modal on backdrop click
//    document.addEventListener('DOMContentLoaded', () => {
//        document.querySelectorAll('.modal').forEach(m => {
//            m.addEventListener('click', e => { if (e.target === m) { m.style.display = 'none'; document.body.style.overflow = ''; } });
//        });
//    });

//    /* =================== DUE PAGE (unchanged logic) =================== */
//    let __allDues = [];
//    async function loadDues() {
//        try {
//            const data = await getJson(`${API_ROOT}/dues`);
//            __allDues = Array.isArray(data) ? data : (Array.isArray(data?.items) ? data.items : []);
//        } catch (e) { console.error('Failed to load dues:', e); __allDues = []; }
//        renderDues(__allDues);
//    }
//    function renderDues(rows) {
//        const totalCustomers = rows.length;
//        const totalAmount = rows.reduce((s, r) => s + (Number(r.due) || 0), 0);
//        const overdue = rows.filter(r =>
//            (r.status || '').toLowerCase() === 'overdue' ||
//            (r.dueDate && new Date(r.dueDate) < new Date() && (Number(r.due) || 0) > 0)
//        ).length;
//        document.getElementById('totalDueCustomers').textContent = totalCustomers;
//        document.getElementById('totalDueAmount').textContent = `₹${totalAmount}`;
//        document.getElementById('overdueCustomers').textContent = overdue;

//        const tbody = document.getElementById('dueTableBody'); if (!tbody) return;
//        tbody.innerHTML = '';
//        rows.forEach(r => {
//            const tr = document.createElement('tr');
//            tr.innerHTML = `
//        <td>${r.name || '-'}</td>
//        <td>${r.phone || '-'}</td>
//        <td>${r.date || '-'}</td>
//        <td>${r.staff || '-'}</td>
//        <td>${r.service || '-'}</td>
//        <td>₹${r.total ?? 0}</td>
//        <td>₹${r.paid ?? 0}</td>
//        <td>₹${r.due ?? 0}</td>
//        <td>${r.dueDate || '-'}</td>
//        <td>${(r.status || '-').toUpperCase()}</td>
//        <td>
//          <button class="btn btn-secondary btn-sm" data-act="edit" data-id="${r.id}">✏</button>
//          <button class="btn btn-secondary btn-sm" data-act="delete" data-id="${r.id}">🗑</button>
//        </td>`;
//            tbody.appendChild(tr);
//        });

//        tbody.querySelectorAll('button[data-act="delete"]').forEach(b => {
//            b.addEventListener('click', async () => {
//                if (!confirm('Delete this due?')) return;
//                const id = b.dataset.id;
//                try {
//                    const res = await fetch(`${API_ROOT}/dues/${id}`, { method: 'DELETE', headers: { ...AUTH } });
//                    if (!res.ok) throw new Error(await res.text().catch(() => ''));
//                    await loadDues();
//                } catch (e) {
//                    alert(`Failed to delete: ${e?.message || e}`);
//                }
//            });
//        });
//        tbody.querySelectorAll('button[data-act="edit"]').forEach(b => {
//            b.addEventListener('click', () => {
//                const id = b.dataset.id;
//                const row = __allDues.find(x => String(x.id) === String(id));
//                if (!row) return;
//                dueCustomerName.value = row.name || '';
//                dueCustomerPhone.value = row.phone || '';
//                dueDate.value = row.date || '';
//                dueStaff.value = row.staff || '';
//                dueService.value = row.service || '';
//                dueTotal.value = row.total || 0;
//                duePaid.value = row.paid || 0;
//                dueDue.value = row.due || 0;
//                dueDueDate.value = row.dueDate || '';
//                dueStatus.value = (row.status || 'unpaid').toLowerCase();
//                openAddDueModal();
//                document.getElementById('addDueForm').dataset.editId = id;
//            });
//        });
//    }

//    document.getElementById('dueSearchInput')?.addEventListener('input', e => {
//        const q = (e.target.value || '').toLowerCase().trim();
//        const filtered = __allDues.filter(r =>
//            (r.name || '').toLowerCase().includes(q) || (r.phone || '').toLowerCase().includes(q)
//        );
//        renderDues(filtered);
//    });
//    function applyDueFilters() {
//        const status = (document.getElementById('filterStatus').value || '').toLowerCase();
//        const from = document.getElementById('filterFrom').value;
//        const to = document.getElementById('filterTo').value;
//        let rows = [...__allDues];
//        if (status) rows = rows.filter(r => (r.status || '').toLowerCase() === status);
//        if (from) rows = rows.filter(r => !r.date || new Date(r.date) >= new Date(from));
//        if (to) rows = rows.filter(r => !r.date || new Date(r.date) <= new Date(to));
//        renderDues(rows); closeDueFilterModal();
//    }
//    window.applyDueFilters = applyDueFilters;

//    document.getElementById('addDueForm')?.addEventListener('submit', async (e) => {
//        e.preventDefault();
//        const body = {
//            name: dueCustomerName.value.trim(),
//            phone: dueCustomerPhone.value.trim(),
//            date: dueDate.value,
//            staff: dueStaff.value.trim(),
//            service: dueService.value.trim(),
//            total: Number(dueTotal.value || 0),
//            paid: Number(duePaid.value || 0),
//            due: Number(dueDue.value || 0),
//            dueDate: dueDueDate.value,
//            status: dueStatus.value
//        };
//        const editId = e.currentTarget.dataset.editId;
//        try {
//            if (editId) {
//                await sendJson(`${API_ROOT}/dues/${editId}`, 'PUT', body);
//                delete e.currentTarget.dataset.editId;
//            } else {
//                await sendJson(`${API_ROOT}/dues`, 'POST', body);
//            }
//            closeAddDueModal(); await loadDues();
//        } catch (err) { alert(String(err?.message || err || 'Failed to save due')); }
//    });

//    /* =================== BOOT =================== */
//    window.addEventListener('DOMContentLoaded', () => {
//        initCurrentDate(); updateCalendarTitle(); generateCalendarDays(); selectDate(selectedDate);
//        preloadDropdowns();

//        // auto-refresh statuses every 60s for selected day
//        setInterval(() => {
//            const iso = `${currentYear}-${pad(currentMonth + 1)}-${pad(selectedDate)}`;
//            loadAppointments(iso);
//        }, 60000);
//    });

//    /* =================== Appointment Form Validation (unchanged) =================== */
//    (function () {
//        const $ = id => document.getElementById(id);
//        const nameRx = /^[A-Za-z\s]{2,50}$/;
//        const phoneRx = /^(?:\+91)?[6-9]\d{9}$/;
//        const moneyRx = /^(?:0|[1-9]\d*)(?:\.\d{1,2})?$/;

//        function setErr(id, msg) {
//            const field = $(id); if (!field) return false;
//            let e = field.nextElementSibling;
//            if (!e || !e.classList.contains('error-text')) {
//                e = document.createElement('div'); e.className = 'error-text'; field.insertAdjacentElement('afterend', e);
//            }
//            e.textContent = msg || '';
//            if (msg) { field.classList.add('invalid'); field.classList.remove('valid'); return false; }
//            field.classList.remove('invalid'); field.classList.add('valid'); return true;
//        }
//        function validateCustomerName() { const v = $('customerName')?.value.trim() || ''; if (!v) return setErr('customerName', 'Customer name is required.'); if (!nameRx.test(v)) return setErr('customerName', 'Only letters/spaces, 2–50 chars.'); return setErr('customerName', ''); }
//        function validateCustomerPhone() { const v = $('customerPhone')?.value.trim() || ''; if (!v) return setErr('customerPhone', 'Phone number is required.'); if (!phoneRx.test(v)) return setErr('customerPhone', 'Enter valid Indian mobile (10 digits or +91XXXXXXXXXX).'); return setErr('customerPhone', ''); }
//        function validateService() { const v = $('serviceType')?.value || ''; return v ? setErr('serviceType', '') : setErr('serviceType', 'Select a service.'); }
//        function validateSubservices() {
//            const box = $('subservices-container'); if (!box || box.style.display === 'none') return true;
//            const any = !!document.querySelector('.subservice-checkbox:checked');
//            let holder = document.getElementById('_sub_err'); if (!holder) { holder = document.createElement('div'); holder.id = '_sub_err'; holder.className = 'error-text'; (document.getElementById('subservices-list') || box).appendChild(holder); }
//            holder.textContent = any ? '' : 'Select at least one subservice.'; return any;
//        }
//        function validateStylist() { const v = $('stylistName')?.value || ''; return v ? setErr('stylistName', '') : setErr('stylistName', 'Select a stylist.'); }
//        function validateDate() {
//            const el = $('appointmentDate'); if (!el?.value) return setErr('appointmentDate', 'Date is required.');
//            const today = new Date(); today.setHours(0, 0, 0, 0);
//            const picked = fromYMD(el.value) || new Date(); // local-safe
//            if (picked < today) return setErr('appointmentDate', 'Date cannot be in the past.');
//            return setErr('appointmentDate', '');
//        }
//        function validateTime() {
//            const d = $('appointmentDate')?.value; const t = $('appointmentTime')?.value;
//            if (!t) return setErr('appointmentTime', 'Time is required.');
//            if (d) {
//                const now = new Date();
//                const picked = toDateTime(d, t);
//                if (fromYMD(d)?.toDateString() === now.toDateString() && picked < now) return setErr('appointmentTime', 'Time must be in the future.');
//            }
//            return setErr('appointmentTime', '');
//        }
//        function recalcAndValidateAmount() {
//            const amtEl = $('fullAmount'); if (!amtEl) return true;
//            let total = 0; document.querySelectorAll('.subservice-checkbox:checked').forEach(cb => total += parseFloat(cb.dataset.price || '0'));
//            if (!isNaN(total)) amtEl.value = total.toFixed(2);
//            const v = (amtEl.value || '').trim();
//            if (!v) return setErr('fullAmount', 'Total is required.');
//            if (!/^(?:0|[1-9]\d*)(?:\.\d{1,2})?$/.test(v)) return setErr('fullAmount', 'Enter a valid amount (max 2 decimals).');
//            return setErr('fullAmount', '');
//        }
//        function validateAll() {
//            return (
//                validateCustomerName() &&
//                validateCustomerPhone() &&
//                validateService() &&
//                validateSubservices() &&
//                validateStylist() &&
//                validateDate() &&
//                validateTime() &&
//                recalcAndValidateAmount()
//            );
//        }
//        ["input", "blur"].forEach(evt => {
//            $('customerName')?.addEventListener(evt, validateCustomerName);
//            $('customerPhone')?.addEventListener(evt, validateCustomerPhone);
//        });
//        $('serviceType')?.addEventListener('change', () => {
//            validateService();
//            setTimeout(() => {
//                validateSubservices(); recalcAndValidateAmount();
//                $('subservices-list')?.addEventListener('change', () => {
//                    validateSubservices(); recalcAndValidateAmount();
//                }, { once: true });
//            }, 0);
//        });
//        $('stylistName')?.addEventListener('change', validateStylist);
//        $('appointmentDate')?.addEventListener('change', () => { validateDate(); validateTime(); });
//        $('appointmentTime')?.addEventListener('change', validateTime);
//        $('subservices-list')?.addEventListener('change', () => { validateSubservices(); recalcAndValidateAmount(); });

//        const form = $('addAppointmentForm');
//        if (form) {
//            form.addEventListener('submit', (e) => { if (!validateAll()) { e.preventDefault(); e.stopImmediatePropagation(); } }, true);
//        }

//        const style = document.createElement('style');
//        style.textContent = `
//      .error-text{ color:#e11d48; font-size:12px; margin-top:4px; }
//      input.invalid, select.invalid{ border-color:#e11d48 !important; outline:none; }
//      input.valid, select.valid{ border-color:#16a34a !important; }
//    `;
//        document.head.appendChild(style);

//        window.validateAppointmentForm = validateAll;
//    })();

//})();