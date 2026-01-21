/* =================== BASE URL =================== */
const base = (window.config?.base_url ? String(window.config.base_url) : '').replace(/\/+$/, '');
const API_ROOT = base ? `${base}/api` : '/api';
const API_STAFFSALARY = `${API_ROOT}/staffsalary`;

/* =================== INPUT VALIDATION =================== */
function validateNumberInput(inputEl) {
    if (!inputEl) return false;
    const val = inputEl.value?.trim() || '';
    if (val === '') return true; // allow empty (0)
    const num = Number(val);
    if (isNaN(num) || num < 0) {
        alert(`Invalid number in field "${inputEl.id}". Must be 0 or positive.`);
        inputEl.focus();
        return false;
    }
    return true;
}

/* =================== HELPERS =================== */
const val = (o, p, c, d = null) => (o && o[p] != null) ? o[p] : (o && o[c] != null ? o[c] : d);
const money = (n) => `₹${Number(n || 0).toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
const pad2 = (x) => (x < 10 ? '0' + x : '' + x);
const isoMonth = (v) => /^\d{4}-\d{2}-\d{2}$/.test(v) ? v : (() => { const d = new Date(v); return isNaN(d) ? `${new Date().getFullYear()}-${pad2(new Date().getMonth() + 1)}-01` : `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-01`; })();
const toNumber = (x) => { const n = Number(x); return isNaN(n) ? 0 : n; };
const computeGross = (b, o, a, d) => toNumber(b) + toNumber(o) + toNumber(a) - toNumber(d);
const computeOutstanding = (g, p, adv) => toNumber(g) - toNumber(p) - toNumber(adv);
const nextStatusFromTotals = (status, out) => status === 'Locked' ? 'Locked' : (out <= 0 ? 'Completed' : (status || 'Pending'));

/* =================== DOM ELEMENTS =================== */
const salaryMonthSelect = document.getElementById('monthSelect');
const staffSelect = document.getElementById('staffSelect');
const staffNameInput = document.getElementById('staffNameInput');
const staffSuggestions = document.getElementById('staffSuggestions');
const salaryTableBody = document.getElementById('salaryTableBody');
const addSalaryBtn = document.getElementById('addSalaryBtn');
const addSalaryModal = document.getElementById('addSalaryModal');
const saveSalaryBtn = document.getElementById('saveSalaryBtn');
const closeModalBtn = document.getElementById('closeModalBtn');
const grossPayableEl = document.getElementById('grossPayable');
const paidTillDateEl = document.getElementById('paidTillDate');
const advancedPaidEl = document.getElementById('advancedPaid');
const advancedPaidCard = document.getElementById('advancedPaidCard');
const outstandingEl = document.getElementById('outstanding');
const lockBtn = document.getElementById('lockBtn');
const unlockBtn = document.getElementById('unlockBtn');
const advPaidBtn = document.getElementById('advPaidBtn');
const advPaidModal = document.getElementById('advPaidModal');
const advStaffSelect = document.getElementById('advStaffSelect');
const advAmountInput = document.getElementById('advAmountInput');
const advPaidSaveBtn = document.getElementById('advPaidSaveBtn');
const advPaidCancelBtn = document.getElementById('advPaidCancelBtn');
const advListModal = document.getElementById('advListModal');
const advListBody = document.getElementById('advListBody');
const advListCloseBtn = document.getElementById('advListCloseBtn');
const advancedPaidInput = document.getElementById('advancedPaidInput');

/* =================== STATE =================== */
let staffList = [];
let currentData = [];
let editSalaryId = null;
let editPrevAdvance = 0;

/* =================== UTILITY FUNCTIONS =================== */
const openModal = el => { if (el) el.style.display = 'block'; };
const closeModal = el => { if (el) el.style.display = 'none'; };
function updateSummary(rows) {
    const totals = rows.reduce((acc, r) => {
        const base = toNumber(val(r, 'BaseSalary', 'baseSalary', 0));
        const ot = toNumber(val(r, 'Overtime', 'overtime', 0));
        const allw = toNumber(val(r, 'Allowance', 'allowance', 0));
        const ded = toNumber(val(r, 'Deduction', 'deduction', 0));
        const adv = toNumber(val(r, 'AdvancedPaid', 'advancedPaid', 0));
        const gross = toNumber(val(r, 'GrossSalary', 'grossSalary', computeGross(base, ot, allw, ded)));
        const paid = toNumber(val(r, 'PaidAmount', 'paidAmount', 0));
        const out = toNumber(val(r, 'Outstanding', 'outstanding', computeOutstanding(gross, paid, adv)));
        acc.gross += gross;
        acc.paid += paid;
        acc.out += out;
        if (adv > 0) acc.advCount += 1;
        return acc;
    }, { gross: 0, paid: 0, out: 0, advCount: 0 });

    if (grossPayableEl) grossPayableEl.textContent = money(totals.gross);
    if (paidTillDateEl) paidTillDateEl.textContent = money(totals.paid);
    if (advancedPaidEl) advancedPaidEl.textContent = String(totals.advCount);
    if (outstandingEl) outstandingEl.textContent = money(totals.out);
}

/* =================== MONTH BUILDER =================== */
function monthValue(d) { const y = d.getFullYear(); const m = (d.getMonth() + 1).toString().padStart(2, '0'); return `${y}-${m}-01`; }
function monthLabel(d) { return `${d.toLocaleString('en-US', { month: 'long' })}, ${d.getFullYear()}`; }
function buildMonthOptions(monthsBack = 24) {
    const preselected = salaryMonthSelect.value || salaryMonthSelect?.querySelector('option')?.value;
    const firstOfThisMonth = new Date(); firstOfThisMonth.setDate(1);
    const opts = [];
    for (let i = 0; i < monthsBack; i++) {
        const d = new Date(firstOfThisMonth.getFullYear(), firstOfThisMonth.getMonth() - i, 1);
        opts.push({ value: monthValue(d), label: monthLabel(d) });
    }
    salaryMonthSelect.innerHTML = opts.map(o => `<option value="${o.value}">${o.label}</option>`).join('');
    const wanted = (preselected && /^\d{4}-\d{2}-\d{2}$/.test(preselected)) ? preselected : monthValue(firstOfThisMonth);
    salaryMonthSelect.value = wanted;
    if (!salaryMonthSelect.value) salaryMonthSelect.selectedIndex = 0;
}
/* =================== FETCH STAFF =================== */
async function fetchStaffList() {
    try {
        const res = await fetch(`${API_STAFFSALARY}/staff`);
        staffList = await res.json();
        staffSelect.innerHTML = '<option value="">All Staff</option>';
        staffSuggestions.innerHTML = '';
        advStaffSelect.innerHTML = '<option value="">Select Staff</option>';
        staffList.forEach(s => {
            staffSelect.appendChild(new Option(s.FullName, s.StaffId));
            const opt = document.createElement('option'); opt.value = s.FullName; staffSuggestions.appendChild(opt);
            advStaffSelect.appendChild(new Option(s.FullName, s.StaffId));
        });
    } catch (e) { console.error('Fetch staff failed', e); }
}

/* =================== FETCH SALARY =================== */
async function fetchSalaryData() {
    const staffId = staffSelect.value;
    const salaryMonth = isoMonth(salaryMonthSelect.value);
    let url = `${API_STAFFSALARY}?salaryMonth=${encodeURIComponent(salaryMonth)}`;
    if (staffId) url += `&staffId=${encodeURIComponent(staffId)}`;

    try {
        const res = await fetch(url);
        const data = await res.json();
        currentData = Array.isArray(data) ? data : [];

        salaryTableBody.innerHTML = '';
        if (!currentData.length) {
            const tr = document.createElement('tr');
            tr.innerHTML = `<td colspan="12" class="text-center text-muted">No data</td>`;
            salaryTableBody.appendChild(tr);
        } else {
            currentData.forEach((row, index) => {
                const tr = document.createElement('tr');
                tr.dataset.id = row.StaffSalaryId;
                const gross = toNumber(row.GrossSalary);
                const out = toNumber(row.Outstanding);
                const status = nextStatusFromTotals(row.Status, out);

                tr.innerHTML = `
<td>${index + 1}</td>
<td>${row.StaffName}</td>
<td>${money(row.BaseSalary)}</td>
<td>${money(row.Overtime)}</td>
<td>${money(row.Allowance)}</td>
<td>${money(row.Deduction)}</td>
<td>${money(gross)}</td>
<td>${money(row.AdvancedPaid || 0)}</td>
<td>${money(row.PaidAmount)}</td>
<td>${money(out)}</td>
<td>${status}</td>
<td class="text-nowrap">
<button class="pay-btn btn btn-sm btn-success" title="Add Payment" aria-label="Add Payment"><i class="fa-solid fa-indian-rupee-sign"></i></button>
<button class="edit-btn btn btn-sm btn-warning ms-1" title="Edit" aria-label="Edit"><i class="fa-solid fa-pen-to-square"></i></button>
<button class="delete-btn btn btn-sm btn-danger ms-1" title="Delete" aria-label="Delete"><i class="fa-solid fa-trash"></i></button>
</td>`;
                salaryTableBody.appendChild(tr);
            });
        }

        attachRowActions();
        updateSummary(currentData);
    } catch (e) { console.error('Fetch salary failed', e); }
}


/* =================== ROW ACTIONS =================== */
function attachRowActions() {
    document.querySelectorAll('.edit-btn').forEach(btn => { btn.onclick = () => openEditModal(btn.closest('tr').dataset.id); });
    document.querySelectorAll('.delete-btn').forEach(btn => { btn.onclick = () => deleteSalary(btn.closest('tr').dataset.id); });
    document.querySelectorAll('.pay-btn').forEach(btn => { btn.onclick = () => openPaymentPrompt(btn.closest('tr').dataset.id); });
}

/* =================== MODALS =================== */
function openEditModal(id = null) {
    editSalaryId = id;
    const row = currentData.find(r => r.StaffSalaryId === id) || {};
    staffNameInput.value = row.StaffName || (staffSelect.selectedIndex > 0 ? staffSelect.options[staffSelect.selectedIndex].text : '');
    document.getElementById('baseSalary').value = row.BaseSalary || 0;
    document.getElementById('overtime').value = row.Overtime || 0;
    document.getElementById('allowance').value = row.Allowance || 0;
    document.getElementById('deduction').value = row.Deduction || 0;
    const staff = staffList.find(s => s.FullName === staffNameInput.value);
    editPrevAdvance = 0;
    if (staff) { const existing = currentData.find(r => r.StaffId === staff.StaffId); if (existing) editPrevAdvance = toNumber(existing.AdvancedPaid); }
    advancedPaidInput.value = 0;
    advancedPaidInput.placeholder = editPrevAdvance ? `Current: ${money(editPrevAdvance)}` : '0';
    openModal(addSalaryModal);
}
closeModalBtn.onclick = () => closeModal(addSalaryModal);
window.addEventListener('keydown', (e) => { if (e.key === 'Escape') closeModal(addSalaryModal); });

/* =================== SAVE SALARY =================== */
saveSalaryBtn.onclick = async () => {
    if (!validateNumberInput(document.getElementById('baseSalary'))) return;
    if (!validateNumberInput(document.getElementById('overtime'))) return;
    if (!validateNumberInput(document.getElementById('allowance'))) return;
    if (!validateNumberInput(document.getElementById('deduction'))) return;
    if (!validateNumberInput(advancedPaidInput)) return;

    const staffIdFilter = staffSelect.value;
    const typedName = (staffNameInput.value || '').trim();
    const staff = staffList.find(s => s.FullName === typedName) || staffList.find(s => s.StaffId === staffIdFilter);
    if (!staff) { alert('Select a valid staff (use suggestions or staff filter).'); return; }

    const base = toNumber(document.getElementById('baseSalary').value);
    const ot = toNumber(document.getElementById('overtime').value);
    const allw = toNumber(document.getElementById('allowance').value);
    const ded = toNumber(document.getElementById('deduction').value);
    const advAdd = toNumber(advancedPaidInput.value);
    const existing = currentData.find(r => r.StaffId === staff.StaffId);
    const prevAdv = existing ? toNumber(existing.AdvancedPaid) : 0;
    const newAdv = (editSalaryId ? (prevAdv + advAdd) : advAdd);
    const gross = computeGross(base, ot, allw, ded);
    const paid = existing ? toNumber(existing.PaidAmount) : 0;
    const out = computeOutstanding(gross, paid, newAdv);
    const nextStatus = nextStatusFromTotals(existing ? existing.Status : null, out);

    const dto = {
        StaffId: staff.StaffId, BaseSalary: base, Overtime: ot, Allowance: allw, Deduction: ded,
        AdvancedPaid: newAdv, GrossSalary: gross, PaidAmount: paid, Outstanding: out,
        Status: nextStatus, SalaryMonth: isoMonth(salaryMonthSelect.value),
        SalonId: existing ? existing.SalonId : '00000000-0000-0000-0000-000000000021',
        BranchId: existing ? existing.BranchId : '00000000-0000-0000-0000-000000000031'
    };

    const url = editSalaryId ? `${API_STAFFSALARY}/${encodeURIComponent(editSalaryId)}` : `${API_STAFFSALARY}`;
    const method = editSalaryId ? 'PUT' : 'POST';

    try {
        const res = await fetch(url, { method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(dto) });
        if (res.ok) { closeModal(addSalaryModal); fetchSalaryData(); }
        else alert('Add/Edit failed!');
    } catch (e) { console.error(e); alert('Add/Edit failed!'); }
};


/* =================== PAYMENT =================== */
function openPaymentPrompt(salaryId) {
    const row = currentData.find(r => r.StaffSalaryId === salaryId);
    if (!row) return;
    let addPay = prompt(`Add payment for ${row.StaffName}:`, 0);
    if (addPay === null) return;
    addPay = toNumber(addPay);
    if (addPay <= 0) { alert('Enter a positive amount.'); return; }
    const base = toNumber(row.BaseSalary);
    const ot = toNumber(row.Overtime);
    const allw = toNumber(row.Allowance);
    const ded = toNumber(row.Deduction);
    const adv = toNumber(row.AdvancedPaid);
    const paid = toNumber(row.PaidAmount) + addPay;
    const gross = computeGross(base, ot, allw, ded);
    const out = computeOutstanding(gross, paid, adv);
    const nextStatus = nextStatusFromTotals(row.Status, out);
    const dto = {
        StaffSalaryId: row.StaffSalaryId, StaffId: row.StaffId, SalonId: row.SalonId, BranchId: row.BranchId,
        SalaryMonth: row.SalaryMonth, BaseSalary: base, Overtime: ot, Allowance: allw, Deduction: ded,
        AdvancedPaid: adv, PaidAmount: paid, GrossSalary: gross, Outstanding: out, Status: nextStatus
    };
    updateSalary(salaryId, dto, 'Payment failed');
}

/* =================== ADVANCED PAID MODAL =================== */
function openAdvPaidModal() { advStaffSelect.value = staffSelect.value || ''; advAmountInput.value = '0'; openModal(advPaidModal); }
function closeAdvPaidModal() { closeModal(advPaidModal); }
advPaidBtn.onclick = openAdvPaidModal; advPaidCancelBtn.onclick = closeAdvPaidModal;
window.addEventListener('keydown', (e) => { if (e.key === 'Escape') closeAdvPaidModal(); });

advPaidSaveBtn.onclick = async () => {
    if (!validateNumberInput(advAmountInput)) return;

    const staffId = advStaffSelect.value;
    const addAmount = toNumber(advAmountInput.value);

    if (!staffId) { alert('Please choose a staff'); return; }
    if (addAmount <= 0) { alert('Enter a positive amount.'); return; }

    const existing = currentData.find(r => r.StaffId === staffId);
    const salaryMonth = isoMonth(salaryMonthSelect.value); // lowercase 'salaryMonth'

    if (existing) {
        const prevAdv = toNumber(existing.AdvancedPaid);
        const newAdv = prevAdv + addAmount;

        const base = toNumber(existing.BaseSalary);
        const ot = toNumber(existing.Overtime);
        const allw = toNumber(existing.Allowance);
        const ded = toNumber(existing.Deduction);
        const paid = toNumber(existing.PaidAmount);

        const gross = computeGross(base, ot, allw, ded);
        const out = computeOutstanding(gross, paid, newAdv);
        const nextStatus = nextStatusFromTotals(existing.Status, out);

        const dto = {
            StaffSalaryId: existing.StaffSalaryId,
            StaffId: existing.StaffId,
            SalonId: existing.SalonId,
            BranchId: existing.BranchId,
            SalaryMonth: salaryMonth,   // corrected here
            BaseSalary: base,
            Overtime: ot,
            Allowance: allw,
            Deduction: ded,
            AdvancedPaid: newAdv,
            PaidAmount: paid,
            GrossSalary: gross,
            Outstanding: out,
            Status: nextStatus
        };

        const ok = await updateSalary(existing.StaffSalaryId, dto, 'Failed to update Advanced Paid', true);
        if (!ok) { alert('Failed to update Advanced Paid'); return; }
    } else {
        // create new salary row if not exists yet
        const dto = {
            StaffId: staffId,
            BaseSalary: 0,
            Overtime: 0,
            Allowance: 0,
            Deduction: 0,
            AdvancedPaid: addAmount,
            PaidAmount: 0,
            GrossSalary: 0,
            Outstanding: addAmount,
            Status: 'Pending',
            SalaryMonth: salaryMonth,  // corrected here
            SalonId: '00000000-0000-0000-0000-000000000021',
            BranchId: '00000000-0000-0000-0000-000000000031'
        };

        try {
            const res = await fetch(`${API_STAFFSALARY}`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(dto)
            });
            if (!res.ok) throw new Error('Create failed');
        } catch (e) { console.error(e); alert('Failed to save Advanced Paid'); return; }
    }

    closeAdvPaidModal();
    fetchSalaryData();
};



/* =================== ADVANCED PAID LIST =================== */
function openAdvListModal() {
    const rows = currentData.filter(r => toNumber(r.AdvancedPaid) > 0);
    advListBody.innerHTML = '';
    if (!rows.length) { advListBody.innerHTML = `<tr><td colspan="3" class="text-center text-muted">No staff have received advance</td></tr>`; }
    else { rows.forEach((r, i) => { const tr = document.createElement('tr'); tr.innerHTML = `<td>${i + 1}</td><td>${r.StaffName}</td><td>${money(r.AdvancedPaid)}</td>`; advListBody.appendChild(tr); }); }
    openModal(advListModal);
}
function closeAdvListModal() { closeModal(advListModal); }
if (advancedPaidCard) advancedPaidCard.onclick = openAdvListModal;
if (advListCloseBtn) advListCloseBtn.onclick = closeAdvListModal;
window.addEventListener('keydown', (e) => { if (e.key === 'Escape') closeAdvListModal(); });

/* =================== UPDATE / DELETE / LOCK =================== */
async function updateSalary(id, dto, failMsg, suppressAlert) {
    try {
        const res = await fetch(`${API_STAFFSALARY}/${encodeURIComponent(id)}`, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(dto) });
        if (res.ok) { fetchSalaryData(); return true; }
        else { if (!suppressAlert) alert(failMsg || 'Update failed'); return false; }
    } catch (e) { console.error(e); if (!suppressAlert) alert(failMsg || 'Update failed'); return false; }
}
async function deleteSalary(id) {
    if (!confirm('Are you sure?')) return;
    try { const res = await fetch(`${API_STAFFSALARY}/${encodeURIComponent(id)}`, { method: 'DELETE' }); if (res.ok) fetchSalaryData(); else alert('Delete failed!'); }
    catch (e) { console.error(e); alert('Delete failed!'); }
}
async function toggleLock(isLocked) {
    const salaryMonth = isoMonth(salaryMonthSelect.value);
    try {
        const res = await fetch(`${API_STAFFSALARY}/lock?salaryMonth=${encodeURIComponent(salaryMonth)}&isLocked=${isLocked}`, { method: 'PUT' });
        if (res.ok) fetchSalaryData(); else alert('Lock action failed');
    } catch (e) { console.error(e); alert('Lock action failed'); }
}

/* =================== EVENTS =================== */
addSalaryBtn.onclick = () => openEditModal(null);
salaryMonthSelect.onchange = fetchSalaryData;
staffSelect.onchange = fetchSalaryData;
if (lockBtn) lockBtn.onclick = () => toggleLock(true);
if (unlockBtn) unlockBtn.onclick = () => toggleLock(false);

/* =================== INIT =================== */
buildMonthOptions();
fetchStaffList();
fetchSalaryData();
