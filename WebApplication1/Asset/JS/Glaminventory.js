/* ===================== Inventory JS (search upgraded) ===================== */

let products = [];
let stockHistory = [];
let currentEditId = null;

document.addEventListener('DOMContentLoaded', async () => {
    await fetchProducts();
    await fetchStockHistory();

    showTab('products'); // Default tab
    renderData();
    updateStockSummary();
    updateFilterSuggestions();

    // Event bindings
    bind('productSearch', 'input', renderData);
    bind('categoryFilter', 'change', renderData);
    bind('typeFilter', 'change', renderData);

    bind('stockSearch', 'input', renderData);
    bind('stockStatusFilter', 'change', renderData);

    bind('historySearch', 'input', renderData);
    bind('historyTypeFilter', 'change', renderData);
    bind('dateFrom', 'change', renderData);
    bind('dateTo', 'change', renderData);

    bind('productForm', 'submit', saveProduct);
    bind('adjustForm', 'submit', saveAdjustment);

    // Show/hide Sale Price input
    document.getElementById('adjustmentType').addEventListener('change', function () {
        const saleGroup = document.getElementById('salePriceGroup');
        if (this.value === 'SALE') {
            saleGroup.style.display = 'block';
            document.getElementById('salePrice').required = true;
        } else {
            saleGroup.style.display = 'none';
            document.getElementById('salePrice').required = false;
        }
    });
});

/* --------------------------- Small helpers --------------------------- */
function bind(id, ev, fn) {
    const el = document.getElementById(id);
    if (el) el.addEventListener(ev, fn);
}
const norm = v => (v == null ? '' : String(v)).toLowerCase().trim();
function includes(v, q) {
    // Matches strings, numbers, dates. Empty query always true here
    if (!q) return true;
    const s = norm(v);
    return s.includes(q);
}
function dateISO(d) {
    try {
        if (!d) return '';
        const dt = (typeof d === 'string') ? new Date(d) : d;
        if (Number.isNaN(dt.getTime())) return '';
        return dt.toISOString().split('T')[0];
    } catch { return ''; }
}

/* ------------------------------- Tabs ------------------------------- */
function showTab(tabName) {
    document.querySelectorAll('.tab-content').forEach(t => t.classList.add('hidden'));
    document.getElementById(`${tabName}-tab`).classList.remove('hidden');

    document.querySelectorAll('.tab').forEach(t => t.classList.remove('active'));
    const btn = document.querySelector(`.tab[onclick="showTab('${tabName}')"]`);
    if (btn) btn.classList.add('active');

    renderData();
}

/* ----------------------------- Fetching ----------------------------- */
async function fetchProducts() {
    try {
        const res = await fetch('/api/Product');
        const data = await res.json();
        products = Array.isArray(data) ? data : [];
    } catch (err) {
        console.error('Error fetching products:', err);
    }
}

async function fetchStockHistory() {
    try {
        const res = await fetch('/api/Product/stock-history');
        const data = await res.json();
        stockHistory = Array.isArray(data) ? data : [];
    } catch (err) {
        console.error('Error fetching stock history:', err);
    }
}

/* ---------------------------- Rendering ----------------------------- */
function renderData() {
    renderProducts();
    renderStock();
    renderHistory();
}

/* ===== Products tab =====
   Search fields covered:
   - Name, Category, Type, Unit
   - Price (as text), SupplierName, CompanyName
   - Stock (number as text)
*/
function renderProducts() {
    const tbody = document.getElementById('productsTable');
    if (!tbody) return;

    const q = norm(document.getElementById('productSearch').value || '');
    const category = document.getElementById('categoryFilter').value;
    const type = document.getElementById('typeFilter').value;

    // Only show stock > 0 (kept from your original)
    const filtered = products.filter(p => {
        const stockOk = (p.Stock || 0) > 0;
        const catOk = !category || p.Category === category;
        const typeOk = !type || p.Type === type;

        // composite search match:
        const match = (
            includes(p.Name, q) ||
            includes(p.Category, q) ||
            includes(p.Type, q) ||
            includes(p.Unit, q) ||
            includes(p.SupplierName, q) ||
            includes(p.CompanyName, q) ||
            includes(p.Stock, q) ||
            includes(Number(p.Price || 0).toFixed(2), q)
        );

        return stockOk && catOk && typeOk && match;
    });

    // Low stock (<=5) on top
    filtered.sort((a, b) => {
        const aLow = (a.Stock || 0) <= 5;
        const bLow = (b.Stock || 0) <= 5;
        if (aLow && !bLow) return -1;
        if (!aLow && bLow) return 1;
        return 0;
    });

    tbody.innerHTML = filtered.map(p => {
        const lowClass = (p.Stock || 0) <= 5 ? 'row-low' : '';
        return `
      <tr class="${lowClass}">
        <td>${p.Name ?? ''}</td>
        <td>${p.Category ?? ''}</td>
        <td>${p.Type ?? ''}</td>
        <td>${p.Unit ?? ''}</td>
        <td>₹${Number(p.Price || 0).toFixed(2)}</td>
        <td>${p.Stock || 0}</td>
        <td>
          <button class="btn btn-edit" onclick="editProduct('${p.ProductId}')">Edit</button>
          <button class="btn btn-adjust" onclick="adjustStock('${p.ProductId}')">Adjust Stock</button>
        </td>
      </tr>
    `;
    }).join('');
}

/* ===== Stock tab =====
   Search fields covered:
   - Product Name, SupplierName, CompanyName
   - ExpiryDate (yyyy-mm-dd), Stock (numeric)
   - Status text (In Stock / Low Stock / Out of Stock)
*/
function renderStock() {
    const tbody = document.getElementById('stockTable');
    if (!tbody) return;

    const q = norm(document.getElementById('stockSearch').value || '');
    const statusFilter = document.getElementById('stockStatusFilter').value; // "", "in-stock", "low-stock", "out-stock"

    const filtered = products.filter(p => {
        const statusText = getStockStatus(p.Stock || 0);                    // e.g., 'In Stock'
        const statusKey = statusText.toLowerCase().replace(/\s/g, '-');     // e.g., 'in-stock'

        const statusOk = !statusFilter || statusKey === statusFilter;
        // your original: hide zero stock in stock view too
        const stockNonZero = (p.Stock || 0) > 0;

        const expISO = dateISO(p.ExpiryDate);
        const match = (
            includes(p.Name, q) ||
            includes(p.SupplierName, q) ||
            includes(p.CompanyName, q) ||
            includes(expISO, q) ||
            includes(p.Stock, q) ||
            includes(statusText, q)
        );

        return stockNonZero && statusOk && match;
    });

    // Low stock first
    filtered.sort((a, b) => {
        const aLow = (a.Stock || 0) <= 5;
        const bLow = (b.Stock || 0) <= 5;
        if (aLow && !bLow) return -1;
        if (!aLow && bLow) return 1;
        return 0;
    });

    const now = new Date();
    const sixMonthsInMillis = 183 * 24 * 60 * 60 * 1000;

    tbody.innerHTML = filtered.map(p => {
        const lowClass = (p.Stock || 0) <= 5 ? 'row-low' : '';
        const expiryDate = p.ExpiryDate ? new Date(p.ExpiryDate) : null;
        const isExpired = expiryDate && expiryDate < now;
        const isExpSoon = expiryDate && (expiryDate - now) <= sixMonthsInMillis;
        const expiryClass = (isExpired || isExpSoon) ? 'highlight-expiry-date' : '';

        return `
      <tr class="${lowClass}">
        <td>${p.Name ?? ''}</td>
        <td>${p.SupplierName ?? ''}</td>
        <td>${p.CompanyName ?? ''}</td>
        <td class="${expiryClass}">${p.ExpiryDate ? dateISO(p.ExpiryDate) : ''}</td>
        <td>${p.Stock || 0}</td>
        <td>${getStockStatus(p.Stock || 0)}</td>
        <td><button class="btn btn-adjust" onclick="adjustStock('${p.ProductId}')">Adjust</button></td>
      </tr>
    `;
    }).join('');
}

/* ===== History tab =====
   Filters kept:
   - Type dropdown (IN/OUT/SALE) mapped from Operation (Added/Used/Sale)
   - Date From / Date To (inclusive)
   Search fields covered:
   - ProductName, Operation text (IN/OUT/SALE/Added/Used/Sale)
   - Notes, Quantity, SalePrice, UpdatedAt (yyyy-mm-dd)
*/
function renderHistory() {
    const tbody = document.getElementById('historyTable');
    if (!tbody) return;

    const q = norm(document.getElementById('historySearch').value || '');
    const type = document.getElementById('historyTypeFilter').value; // "", IN, OUT, SALE
    const fromDate = document.getElementById('dateFrom').value;
    const toDate = document.getElementById('dateTo').value;

    const filtered = stockHistory.filter(h => {
        // Normalize op text
        const rawOp = (h.Operation || '').toString().toUpperCase(); // 'ADDED' | 'USED' | 'SALE'
        const asType = rawOp === 'ADDED' ? 'IN' : (rawOp === 'USED' ? 'OUT' : rawOp); // IN | OUT | SALE

        // Type filter
        const opMatch = !type || type === asType;

        // Date range (inclusive)
        const dt = h.UpdatedAt ? new Date(h.UpdatedAt) : null;
        const fromOk = !fromDate || (dt && dt >= new Date(fromDate + 'T00:00:00'));
        const toOk = !toDate || (dt && dt <= new Date(toDate + 'T23:59:59'));

        // Search across many fields (includes sale/sale price)
        const saleFlag = !!h.IsSale || rawOp === 'SALE';
        const saleText = saleFlag ? 'sale' : '';
        const qty = Math.abs(Number(h.Quantity || 0));
        const priceText = h.SalePrice != null ? Number(h.SalePrice).toFixed(2) : '';

        const match = (
            includes(h.ProductName, q) ||
            includes(asType, q) ||              // IN/OUT/SALE
            includes(rawOp, q) ||               // ADDED/USED/SALE
            includes(saleText, q) ||            // "sale" keyword
            includes(h.Notes, q) ||
            includes(qty, q) ||
            includes(priceText, q) ||
            includes(dateISO(h.UpdatedAt), q)
        );

        return opMatch && fromOk && toOk && match;
    });

    tbody.innerHTML = filtered.map(r => {
        const isSale = !!r.IsSale || (String(r.Operation || '').toUpperCase() === 'SALE');
        const opText = isSale ? 'Sale' : (r.Operation || '');
        const salePriceCell = isSale ? ('₹' + Number(r.SalePrice || 0).toFixed(2)) : '—';

        return `
      <tr>
        <td>${opText}</td>
        <td>${r.UpdatedAt ? r.UpdatedAt.split('T')[0] : ''}</td>
        <td>${r.ProductName || ''}</td>
        <td>${Math.abs(Number(r.Quantity || 0))}</td>
        <td>${salePriceCell}</td>
        <td>${r.Notes || ''}</td>
      </tr>
    `;
    }).join('');
}

/* ----------------------------- Helpers ------------------------------ */
function getStockStatus(stock) {
    if (Number(stock) === 0) return 'Out of Stock';
    if (Number(stock) < 5) return 'Low Stock';
    return 'In Stock';
}

function updateStockSummary() {
    if (!document.getElementById('totalProducts')) return;
    document.getElementById('totalProducts').textContent = products.length;
    document.getElementById('inStockCount').textContent = products.filter(p => (p.Stock || 0) >= 5).length;
    document.getElementById('lowStockCount').textContent = products.filter(p => (p.Stock || 0) > 0 && (p.Stock || 0) < 5).length;
    document.getElementById('outStockCount').textContent = products.filter(p => (p.Stock || 0) === 0).length;
}

function updateFilterSuggestions() {
    const categories = [...new Set(products.map(p => p.Category).filter(Boolean))].sort();
    const types = [...new Set(products.map(p => p.Type).filter(Boolean))].sort();

    document.getElementById('categoryFilter').innerHTML =
        '<option value="">All Categories</option>' +
        categories.map(c => `<option value="${c}">${c}</option>`).join('');

    document.getElementById('typeFilter').innerHTML =
        '<option value="">All Types</option>' +
        types.map(t => `<option value="${t}">${t}</option>`).join('');
}

/* -------------------------- Modal Open/Edit ------------------------- */
function openAddProductModal() {
    currentEditId = null;
    document.getElementById('modalTitle').textContent = 'Add Product';
    document.getElementById('productForm').reset();
    document.getElementById('productModal').style.display = 'block';
}

function editProduct(id) {
    const p = products.find(x => x.ProductId === id);
    if (!p) return;

    currentEditId = id;
    document.getElementById('modalTitle').textContent = 'Edit Product';
    document.getElementById('productName').value = p.Name || '';
    document.getElementById('productCategory').value = p.Category || '';
    document.getElementById('productBrand').value = p.Type || '';
    document.getElementById('productSize').value = p.Unit || '';
    document.getElementById('productPrice').value = p.Price || 0;
    document.getElementById('supplierName').value = p.SupplierName || '';
    document.getElementById('companyName').value = p.CompanyName || '';
    document.getElementById('expiryDate').value = p.ExpiryDate ? p.ExpiryDate.split('T')[0] : '';
    document.getElementById('productStock').value = p.Stock || 0;
    document.getElementById('productModal').style.display = 'block';
}

function adjustStock(id) {
    const p = products.find(x => x.ProductId === id);
    if (!p) return;

    currentEditId = id;
    document.getElementById('adjustProductName').value = p.Name || '';
    document.getElementById('currentStock').value = p.Stock || 0;
    document.getElementById('adjustQuantity').value = '';
    document.getElementById('adjustNotes').value = '';
    document.getElementById('adjustmentType').value = 'IN';
    document.getElementById('salePriceGroup').style.display = 'none';
    document.getElementById('salePrice').value = '';
    document.getElementById('adjustModal').style.display = 'block';
}

/* ------------------------------ Save ------------------------------- */
async function saveProduct(e) {
    e.preventDefault();

    const productData = {
        SalonId: "00000000-0000-0000-0000-000000000021",
        Name: (document.getElementById('productName').value || '').trim(),
        Category: (document.getElementById('productCategory').value || '').trim(),
        Type: (document.getElementById('productBrand').value || '').trim(),
        Unit: (document.getElementById('productSize').value || '').trim(),
        Price: parseFloat(document.getElementById('productPrice').value) || 0,
        SupplierName: (document.getElementById('supplierName').value || '').trim(),
        CompanyName: (document.getElementById('companyName').value || '').trim(),
        ExpiryDate: document.getElementById('expiryDate').value || null,
        InitialStock: parseInt(document.getElementById('productStock').value) || 0
    };

    if (!productData.Name) return displayMessage('❌ Product name is required', 'error');

    try {
        const url = currentEditId ? `/api/Product/${currentEditId}` : '/api/Product';
        const method = currentEditId ? 'PUT' : 'POST';

        const res = await fetch(url, {
            method,
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(productData)
        });

        if (res.ok) {
            await fetchProducts();
            await fetchStockHistory();
            renderData();
            updateStockSummary();
            closeModal('productModal');
            displayMessage('✅ Product saved successfully!', 'success');
        } else {
            const error = await res.text();
            displayMessage('❌ Error: ' + error, 'error');
        }
    } catch (err) {
        console.error(err);
        displayMessage('❌ Failed to connect to server', 'error');
    }
}

async function saveAdjustment(e) {
    e.preventDefault();

    const adjType = document.getElementById('adjustmentType').value; // IN | OUT | SALE
    const qty = parseInt(document.getElementById('adjustQuantity').value);
    const notes = (document.getElementById('adjustNotes').value || '').trim();
    const salePrice = adjType === 'SALE' ? parseFloat(document.getElementById('salePrice').value) : null;

    if (!adjType || isNaN(qty) || qty <= 0) {
        return displayMessage('Enter a valid quantity and type', 'error');
    }

    const product = products.find(p => p.ProductId === currentEditId);
    if (!product) return displayMessage('Product not found', 'error');

    if ((adjType === 'OUT' || adjType === 'SALE') && (product.Stock || 0) < qty) {
        return displayMessage('Not enough stock', 'error');
    }

    const adjustmentData = {
        Quantity: qty,
        Operation: adjType === 'IN' ? 'Added' : (adjType === 'OUT' ? 'Used' : 'Sale'),
        Notes: notes,
        IsSale: adjType === 'SALE',
        SalePrice: salePrice
    };

    try {
        const res = await fetch(`/api/Product/${currentEditId}/stock`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(adjustmentData)
        });

        if (res.ok) {
            await fetchProducts();
            await fetchStockHistory();
            renderData();
            updateStockSummary();
            closeModal('adjustModal');
            displayMessage('✅ Stock updated!', 'success');
        } else {
            const errMsg = await res.text();
            displayMessage('❌ Error updating stock: ' + errMsg, 'error');
        }
    } catch (err) {
        console.error(err);
        displayMessage('❌ Server not reachable', 'error');
    }
}

/* ----------------------------- UI helpers --------------------------- */
function displayMessage(msg, type) {
    const el = document.createElement('div');
    el.className = type === 'success' ? 'success-message' : 'error-message';
    el.textContent = msg;
    document.body.appendChild(el);
    setTimeout(() => el.remove(), 3000);
}
function closeModal(id) {
    document.getElementById(id).style.display = 'none';
}

/* ======== Expiry Alerts (RED) — unchanged from your version ======== */
(function injectExpiryAlertStyles() {
    const css = `
  .expiry-alert-wrap{position:sticky;top:0;z-index:9999;padding:10px 12px;margin:0 0 12px 0;border:1px solid #ffb3b3;background:#ffe6e6;color:#b30000;border-radius:8px;display:none;align-items:flex-start;gap:10px}
  .expiry-alert-wrap strong{color:#990000}
  .expiry-alert-close{margin-left:auto;cursor:pointer;font-weight:700;border:none;background:transparent;color:#990000;font-size:16px}
  .expiry-alert-list{margin:4px 0 0 0;padding-left:18px}
  `;
    const style = document.createElement('style');
    style.textContent = css;
    document.head.appendChild(style);
})();
function ensureExpiryAlertHost() {
    let host = document.getElementById('expiryAlertHost');
    if (!host) {
        host = document.createElement('div');
        host.id = 'expiryAlertHost';
        host.className = 'expiry-alert-wrap';
        host.innerHTML = `
      <div>
        <div id="expiryAlertTitle"><strong>Expiry Alert:</strong></div>
        <div id="expiryAlertBody"></div>
      </div>
      <button class="expiry-alert-close" aria-label="Dismiss" title="Dismiss">&times;</button>
    `;
        document.body.insertBefore(host, document.body.firstChild);
        host.querySelector('.expiry-alert-close').addEventListener('click', () => {
            host.style.display = 'none';
        });
    }
    return host;
}
function computeExpiryBuckets(now = new Date()) {
    const sixMonthsMs = 1000 * 60 * 60 * 24 * 183;
    const expired = [];
    const expiringSoon = [];

    if (Array.isArray(products)) {
        for (const p of products) {
            // ✅ NEW: skip products that are out of stock
            if (!p || (p.Stock || 0) <= 0) continue;

            if (!p.ExpiryDate) continue;
            const dStr = typeof p.ExpiryDate === 'string'
                ? p.ExpiryDate.split('T')[0]
                : p.ExpiryDate;
            const d = new Date(dStr);
            if (isNaN(d)) continue;

            const diff = d.getTime() - now.getTime();
            if (diff < 0) expired.push(p);
            else if (diff <= sixMonthsMs) expiringSoon.push(p);
        }
    }
    return { expired, expiringSoon };
}

function renderExpiryAlert() {
    const host = ensureExpiryAlertHost();
    const { expired, expiringSoon } = computeExpiryBuckets();
    if (expired.length === 0 && expiringSoon.length === 0) {
        host.style.display = 'none';
        return;
    }
    const parts = [];
    if (expired.length > 0) {
        const names = expired.slice(0, 5).map(p => p.Name).filter(Boolean);
        parts.push(`<div><strong>${expired.length} expired</strong>${names.length ? ` — ${names.join(', ')}${expired.length > 5 ? '…' : ''}` : ''}</div>`);
    }
    if (expiringSoon.length > 0) {
        const names = expiringSoon.slice(0, 5).map(p => p.Name).filter(Boolean);
        parts.push(`<div><strong>${expiringSoon.length} expiring within 6 months</strong>${names.length ? ` — ${names.join(', ')}${expiringSoon.length > 5 ? '…' : ''}` : ''}</div>`);
    }
    document.getElementById('expiryAlertBody').innerHTML =
        `<ul class="expiry-alert-list"><li>${parts.join('</li><li>')}</li></ul>`;
    host.style.display = 'flex';
}
(function setupExpiryObservers() {
    ensureExpiryAlertHost();
    const targets = ['productsTable', 'stockTable'].map(id => document.getElementById(id)).filter(Boolean);
    const observer = new MutationObserver(() => { renderExpiryAlert(); });
    targets.forEach(t => observer.observe(t, { childList: true, subtree: true }));
    let tries = 0;
    const poll = setInterval(() => {
        renderExpiryAlert();
        tries++;
        if (tries > 10) clearInterval(poll);
    }, 700);
    document.addEventListener('DOMContentLoaded', renderExpiryAlert);
    window.addEventListener('focus', renderExpiryAlert);
})();
