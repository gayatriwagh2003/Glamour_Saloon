/* =================== BASE URL + AUTH (same style; base_url only) =================== */
const _BASE = (window.config && config.base_url ? String(config.base_url) : '').replace(/\/+$/, '');
const API_COUPONS = _BASE ? `${_BASE}/api/coupons` : `/api/coupons`;

function getAuthHeaders(extra = {}) {
    const token = localStorage.getItem("token");
    return {
        ...(extra || {}),
        ...(token ? { "Authorization": `Bearer ${token}` } : {})
    };
}

// Helpers
async function getJson(url) {
    const res = await fetch(url, { headers: getAuthHeaders() });
    const txt = await res.text();
    let data; try { data = txt ? JSON.parse(txt) : null; } catch { data = txt; }
    if (!res.ok) throw new Error(typeof data === "string" ? data : (data?.message || `${res.status} ${res.statusText}`));
    return data;
}
async function sendJson(url, method, bodyObj) {
    const res = await fetch(url, {
        method,
        headers: { "Content-Type": "application/json", ...getAuthHeaders() },
        body: JSON.stringify(bodyObj)
    });
    const txt = await res.text();
    let data; try { data = txt ? JSON.parse(txt) : null; } catch { data = txt; }
    if (!res.ok) throw new Error(typeof data === "string" ? data : (data?.message || `${res.status} ${res.statusText}`));
    return data;
}
async function delJson(url) {
    const res = await fetch(url, { method: "DELETE", headers: getAuthHeaders() });
    if (!res.ok) throw new Error(`Delete failed: ${res.status} ${res.statusText}`);
    return true;
}

/* =================== MAIN =================== */
document.addEventListener("DOMContentLoaded", function () {
    const couponForm = document.getElementById("coupon-form");
    const couponTbody = document.getElementById("coupon-tbody");
    const searchInput = document.querySelector('.search-input');
    const statusSelect = document.getElementById('coupon-status-filter');
    const typeSelect = document.getElementById('coupon-type-filter');

    searchInput?.addEventListener('input', filterCoupons);
    statusSelect?.addEventListener('change', filterCoupons);
    typeSelect?.addEventListener('change', filterCoupons);

    loadCoupons();

    // Load all coupons
    async function loadCoupons() {
        try {
            const data = await getJson(`${API_COUPONS}`);
            couponTbody.innerHTML = "";
            (data || []).forEach(coupon => {
                const row = document.createElement("tr");
                row.innerHTML = `
          <td><strong>${coupon.Code}</strong></td>
          <td>${coupon.Description ?? ''}</td>
          <td>${coupon.IsPercentage ? "Percentage" : "Fixed"}</td>
          <td>${coupon.DiscountAmount}${coupon.IsPercentage ? "%" : ""}</td>
          <td>${coupon.IsActive ? "Active" : "Inactive"}</td>
          <td>
            <button class="btn-edit" onclick="editCoupon('${coupon.CouponId}')">Edit</button>
            <button class="btn-delete" onclick="deleteCoupon('${coupon.CouponId}')">Delete</button>
          </td>`;
                couponTbody.appendChild(row);
            });
            filterCoupons();
        } catch (error) {
            console.error("Failed to load coupons:", error);
        }
    }

    // EDIT
    window.editCoupon = async function (couponId) {
        try {
            const coupon = await getJson(`${API_COUPONS}/${couponId}`);
            couponForm.setAttribute("data-coupon-id", coupon.CouponId); // Save real CouponId

            document.getElementById("coupon-modal-title").textContent = "Edit Coupon";
            document.getElementById("coupon-code").value = coupon.Code ?? '';
            document.getElementById("coupon-name").value = coupon.Description ?? '';
            document.getElementById("coupon-type").value = coupon.IsPercentage ? "PERCENTAGE" : "FIXED";
            document.getElementById("coupon-discount").value = coupon.DiscountAmount ?? 0;

            openModal("coupon-modal");
        } catch (err) {
            console.error("Failed to load coupon:", err);
        }
    };

    // DELETE
    window.deleteCoupon = async function (couponId) {
        if (!confirm("Are you sure you want to delete this coupon?")) return;
        try {
            await delJson(`${API_COUPONS}/${couponId}`);
            alert("Coupon deleted successfully.");
            loadCoupons();
        } catch (err) {
            console.error("Failed to delete coupon:", err);
        }
    };

    // SUBMIT: Add or Edit
    couponForm.addEventListener("submit", async function (e) {
        e.preventDefault();

        const couponId = couponForm.getAttribute("data-coupon-id");
        const dto = {
            Code: document.getElementById("coupon-code").value.trim(),
            Description: document.getElementById("coupon-name").value.trim(),
            IsPercentage: document.getElementById("coupon-type").value === "PERCENTAGE",
            DiscountAmount: parseFloat(document.getElementById("coupon-discount").value),
            IsActive: true
        };

        try {
            if (couponId) {
                await sendJson(`${API_COUPONS}/${couponId}`, "PUT", dto);
                alert("Coupon updated successfully.");
            } else {
                await sendJson(`${API_COUPONS}`, "POST", dto);
                alert("Coupon created successfully.");
            }
            closeModal();
            couponForm.reset();
            couponForm.removeAttribute("data-coupon-id");
            loadCoupons();
        } catch (err) {
            console.error("Save failed:", err);
            alert("Error saving coupon.");
        }
    });

    // OPEN ADD MODAL
    window.openCouponModal = function () {
        couponForm.reset();
        couponForm.removeAttribute("data-coupon-id"); // Must be blank for POST
        document.getElementById("coupon-modal-title").textContent = "Add Coupon";
        openModal("coupon-modal");
    };

    // MODAL UTILS
    window.closeModal = function () {
        document.getElementById('modal-overlay').style.display = 'none';
        document.querySelectorAll('.modal').forEach(m => m.style.display = 'none');
    };
    function openModal(modalId) {
        document.getElementById('modal-overlay').style.display = 'block';
        document.getElementById(modalId).style.display = 'block';
    }

    // FILTER
    function filterCoupons() {
        const searchTerm = (searchInput?.value || '').toLowerCase();
        const statusValue = statusSelect?.value || 'All';
        const typeValue = typeSelect?.value || 'All';

        couponTbody.querySelectorAll('tr').forEach(row => {
            const code = row.cells[0].textContent.toLowerCase();
            const name = row.cells[1].textContent.toLowerCase();
            const type = row.cells[2].textContent.trim();
            const status = row.cells[4].textContent.trim();

            const matchesSearch = code.includes(searchTerm) || name.includes(searchTerm);
            const matchesStatus = statusValue === 'All' || status.toLowerCase() === statusValue.toLowerCase();
            const matchesType = typeValue === 'All' || type.toLowerCase() === typeValue.toLowerCase();

            row.style.display = (matchesSearch && matchesStatus && matchesType) ? '' : 'none';
        });
    }
});
