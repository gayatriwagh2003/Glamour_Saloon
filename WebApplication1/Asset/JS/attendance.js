// =================== BASE URL + AUTH (same style) ===================
const API_ATTENDANCE = (config && config.base_url ? String(config.base_url) : '').replace(/\/+$/, '') + '/api/staff/attendance';

// helpers
async function getJson(url, opts = {}) {
    const res = await fetch(url, {
        ...opts,
        headers: {
            "Content-Type": "application/json",
            ...(opts.headers || {}),
        },
    });
    const txt = await res.text();
    let data = null; try { data = txt ? JSON.parse(txt) : null; } catch { }
    if (!res.ok) throw new Error((data && (data.message || data.Message)) || txt || `${res.status} ${res.statusText}`);
    return data;
}


async function sendJson(url, method, bodyObj) {
    const res = await fetch(url, {
        method,
        headers: { "Content-Type": "application/json" }, // Removed AUTH_HEADER
        body: JSON.stringify(bodyObj)
    });
    const txt = await res.text();
    let data = null; try { data = txt ? JSON.parse(txt) : null; } catch { data = txt; }
    if (!res.ok) throw new Error((data && (data.message || data.Message)) || txt || `${res.status} ${res.statusText}`);
    return data;
}


// =================== STATE ===================
let staffData = [];

// =================== INIT ===================
document.addEventListener('DOMContentLoaded', () => {
    loadAttendanceTable();
});

// =================== LOADERS ===================
async function loadAttendanceTable() {
    try {
        const data = await getJson(`${API_ATTENDANCE}`);
        renderAttendanceTable(data || []);
    } catch (error) {
        console.error('Failed to load attendance data:', error);

        alert('❌ Failed to load attendance data.');
    }
}

// =================== RENDER ===================
function renderAttendanceTable(data) {
    const tbody = document.getElementById('attendanceTableBody');
    if (!tbody) return;
    tbody.innerHTML = '';

    (data || []).forEach(row => {
        const totalHours = calculateTotalHours(row);
        const tr = document.createElement('tr');
        tr.innerHTML = `
      <td>${row.staffName || '-'}</td>
      <td>${formatDate(row.attendanceDate)}</td>
      <td>${row.checkInTime || '-'}</td>
      <td>${row.checkOutTime || '-'}</td>
      <td>${formatDuration(totalHours)}</td>
      <td>
        <button onclick="markInTime('${row.staffId}')">Check In</button>
        <button onclick="addBreak('${row.attendanceId}')">Add Break</button>
        <button onclick="markOutTime('${row.attendanceId}')">Check Out</button>
      </td>`;
        tbody.appendChild(tr);
    });
}

// =================== FORMATTERS ===================
function formatDate(dateStr) {
    return dateStr ? new Date(dateStr).toLocaleDateString('en-IN') : '-';
}
function formatDuration(minutes) {
    const h = Math.floor((minutes || 0) / 60);
    const m = (minutes || 0) % 60;
    return `${h}h ${m}m`;
}
function calculateTotalHours(row) {
    if (!row.checkInTime || !row.checkOutTime) return 0;

    const checkIn = new Date(`1970-01-01T${row.checkInTime}`);
    const checkOut = new Date(`1970-01-01T${row.checkOutTime}`);
    let total = (checkOut - checkIn) / 60000;

    if (Array.isArray(row.breaks)) {
        row.breaks.forEach(b => {
            const start = new Date(`1970-01-01T${b.breakStartTime}`);
            const end = new Date(`1970-01-01T${b.breakEndTime}`);
            total -= (end - start) / 60000;
        });
    }
    return Math.max(total, 0);
}
function hhmmNow() {
    const now = new Date();
    return `${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}`;
}
function ymdToday() {
    return new Date().toISOString().split('T')[0];
}

// =================== ACTIONS ===================
// --- Check In ---
async function markInTime(staffId) {
    const body = {
        staffId,
        attendanceDate: ymdToday(),
        checkInTime: hhmmNow()
    };
    try {
        await sendJson(`${API_ATTENDANCE}/mark-attendance`, 'POST', body);
        alert('✅ Check-in recorded.');
        loadAttendanceTable();
    } catch (err) {
        console.error(err);
        alert('❌ Error while marking in-time: ' + err.message);
    }
}

// --- Check Out ---
async function markOutTime(attendanceId) {
    const body = {
        attendanceId,
        checkOutTime: hhmmNow()
    };
    try {
        await sendJson(`${API_ATTENDANCE}/mark-attendance`, 'PUT', body);
        alert('✅ Check-out recorded.');
        loadAttendanceTable();
    } catch (err) {
        console.error(err);
        alert('❌ Error while marking out-time: ' + err.message);
    }
}

// --- Add Break ---
async function addBreak(attendanceId) {
    const breakStart = prompt('Enter Break Start Time (HH:mm)');
    const breakEnd = prompt('Enter Break End Time (HH:mm)');
    const breakReason = prompt('Reason for Break:');
    if (!breakStart || !breakEnd || !breakReason) {
        alert("⚠️ All fields are required.");
        return;
    }

    const body = { attendanceId, breakStartTime: breakStart, breakEndTime: breakEnd, breakReason };
    try {
        await sendJson(`${API_ATTENDANCE}/add-break`, 'POST', body);
        alert('✅ Break added.');
        loadAttendanceTable();
    } catch (err) {
        console.error(err);
        alert('❌ Error while adding break: ' + err.message);
    }
}
