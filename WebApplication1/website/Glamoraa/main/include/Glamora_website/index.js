// ---- Base URL (shared) ----
const BASE = String(window.config?.base_url || "").replace(/\/+$/, "");
const API_ROOT = `${BASE}/api`;

// --- INITIALIZE LIBRARIES ---
AOS.init();

const exploreSwiper = new Swiper(".mySwiper", {
    slidesPerView: 3,
    spaceBetween: 30,
    loop: false,
    pagination: { el: ".swiper-pagination", clickable: true },
    navigation: { nextEl: ".swiper-button-next", prevEl: ".swiper-button-prev" },
    breakpoints: { 1024: { slidesPerView: 3 }, 768: { slidesPerView: 2 }, 480: { slidesPerView: 1 } }
});

const feedbackSwiper = new Swiper(".feedback-swiper", {
    loop: true,
    pagination: { el: ".feedback-pagination", clickable: true }
});

/* ---------------------------
   USER NAV HELPERS (NEW)
--------------------------- */
function escapeHtml(s = "") {
    return s.replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}
function getStoredUser() {
    const token = localStorage.getItem("token");
    if (!token) return null;
    return {
        token,
        role: localStorage.getItem("role") || "Customer",
        name: localStorage.getItem("name") || "User",
        id:
            localStorage.getItem("CustomerId") ||
            localStorage.getItem("StaffId") ||
            localStorage.getItem("AdminId") ||
            null,
    };
}
function renderAuthNav() {
    const slot = document.getElementById("authNav");
    if (!slot) return;

    const user = getStoredUser();

    // Not logged in → LOGIN link
    if (!user) {
        slot.className = "";
        slot.innerHTML = `<a href="javascript:void(0)" onclick="openLoginModal()">LOGIN</a>`;
        return;
    }

    const initial = (user.name?.trim()?.[0] || "U").toUpperCase();
    const label = `Hello ${escapeHtml(user.name)}`;

    // Logged in → ONLY Logout in dropdown
    slot.className = "user-nav";
    slot.innerHTML = `
    <button class="user-toggle" id="userToggle" aria-expanded="false" aria-controls="userDropdown">
      <span class="user-avatar">${initial}</span>
      <span class="user-label">${label}</span>
      <i class="fa fa-chevron-down caret"></i>
    </button>
    <div class="user-dropdown" id="userDropdown" hidden>
      <button type="button" class="menu-item logout" id="logoutBtn">Logout</button>
    </div>
  `;

    const toggle = document.getElementById("userToggle");
    const dd = document.getElementById("userDropdown");
    const logoutBtn = document.getElementById("logoutBtn");

    const closeMenu = () => {
        dd.setAttribute("hidden", "");
        toggle.setAttribute("aria-expanded", "false");
    };

    toggle.addEventListener("click", (e) => {
        e.stopPropagation();
        const willOpen = dd.hasAttribute("hidden");
        if (willOpen) {
            dd.removeAttribute("hidden");
            toggle.setAttribute("aria-expanded", "true");
        } else {
            closeMenu();
        }
    });

    // click outside → close
    document.addEventListener("click", (e) => {
        if (!slot.contains(e.target)) closeMenu();
    });

    // keyboard support
    toggle.addEventListener("keydown", (e) => {
        if (e.key === "Escape") closeMenu();
        if (e.key === " " || e.key === "Enter") { e.preventDefault(); toggle.click(); }
    });

    // Logout
    logoutBtn.addEventListener("click", (e) => {
        e.preventDefault();
        logout();
    });
}

function logout() {
    ["token", "role", "name", "CustomerId", "StaffId", "AdminId"].forEach(k => localStorage.removeItem(k));
    window.location.href = "index.html"; 
}

document.addEventListener("DOMContentLoaded", renderAuthNav);


// --- MODAL CONTROL FUNCTIONS ---
function openLoginModal() {
    document.getElementById("registerModal").style.display = "none";
    document.getElementById("emailVerificationModal").style.display = "none";
    document.getElementById("resetPasswordModal").style.display = "none";
    document.getElementById("loginModal").style.display = "block";
}
function closeLoginModal() { document.getElementById("loginModal").style.display = "none"; }

function openRegisterModal() {
    document.getElementById("loginModal").style.display = "none";
    document.getElementById("registerModal").style.display = "block";
    const now = new Date();
    const IST = new Date(now.getTime() + 5.5 * 60 * 60 * 1000);
    const el = document.getElementById("createdAt");
    if (el) el.value = IST.toISOString().slice(0, 16);
}
function closeRegisterModal() { document.getElementById("registerModal").style.display = "none"; }

function openEmailVerificationModal() {
    document.getElementById("loginModal").style.display = "none";
    document.getElementById("emailVerificationModal").style.display = "block";
}
function closeEmailVerificationModal() { document.getElementById("emailVerificationModal").style.display = "none"; }
function closeResetPasswordModal() { document.getElementById("resetPasswordModal").style.display = "none"; }

// --- UTILITY FUNCTIONS ---
function togglePasswordVisibility(checkbox) {
    const field = checkbox.closest('.form-group, .show-password')
        ?.previousElementSibling?.querySelector('input[type="password"], input[type="text"]');
    if (field) field.type = checkbox.checked ? "text" : "password";
}
function toggleResetPasswordVisibility() {
    const isChecked = document.querySelector('#resetPasswordForm input[type="checkbox"]')?.checked;
    const newPass = document.getElementById("newPassword");
    const confirmPass = document.getElementById("confirmPassword");
    if (newPass) newPass.type = isChecked ? "text" : "password";
    if (confirmPass) confirmPass.type = isChecked ? "text" : "password";
}

// --- FORM SUBMISSION HANDLERS ---

// Login (homepage modal)
document.getElementById("loginForm").addEventListener("submit", async function (e) {
    e.preventDefault();
    const username = document.querySelector('#loginModal input[name="username"]').value.trim();
    const password = document.querySelector('#loginModal input[name="password"]').value.trim();
    const role = "customer";

    if (!username || !password) { alert("Please fill all fields."); return; }

    const data = { Username: username, Password: password };
    const loginUrl = `${API_ROOT}/login/${role}`;

    try {
        const res = await fetch(loginUrl, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(data),
        });
        const result = await res.json().catch(() => ({}));

        if (res.ok) {
            alert("Login successful!");
            // store everything we get
            localStorage.setItem("token", result.Token);
            localStorage.setItem("role", result.Role);
            localStorage.setItem("name", result.Name);
            if (result.CustomerId) localStorage.setItem("CustomerId", result.CustomerId);
            if (result.StaffId) localStorage.setItem("StaffId", result.StaffId);
            if (result.AdminId) localStorage.setItem("AdminId", result.AdminId);

            renderAuthNav();   // refresh navbar
            closeLoginModal(); // close modal

            // keep your redirects
            if (result.Role === "Admin") window.location.href = "admin_dashboard.html";
            else if (result.Role === "Staff") window.location.href = "staff_dashboard.html";
            else window.location.href = "index.html";

        } else {
            alert("Login failed: " + (result.message || result.Message || "Invalid credentials."));
        }
    } catch (err) {
        alert("Network error: " + err.message);
    }
});

// Registration (modal)
document.getElementById("registrationForm").addEventListener("submit", async function (e) {
    e.preventDefault();
    const form = e.target;

    const fullName = form.querySelector('input[name="fullName"]').value.trim();
    const email = form.querySelector('input[name="email"]').value.trim();
    const phoneNumber = form.querySelector('input[name="phoneNumber"]').value.trim();

    // Support both names: recommended "anniversaryDate"; fallback "Anniversary Date"
    const dob = form.querySelector('input[name="dob"]')?.value || "";
    const anniversaryDate =
        form.querySelector('input[name="anniversaryDate"]')?.value ||
        form.querySelector('input[name="Anniversary Date"]')?.value || "";

    const gender = form.querySelector('select[name="gender"]').value;
    const password = form.querySelector('input[name="password"]').value;

    if (!fullName || !email || !phoneNumber || !dob || !gender || !password) {
        alert("Please fill all the fields.");
        return;
    }

    // Backend expects DateOfBirth / AnniversaryDate (nullable DateTime?)
    const payload = {
        fullName,
        email,
        phoneNumber,
        gender,
        password,
        DateOfBirth: dob || null,
        AnniversaryDate: anniversaryDate || null,
        // optional flags if you add checkboxes later:
        // TermsAccepted: true,
        // SubscribeToUpdates: false,
        // MarketingConsent: false,
    };

    try {
        const res = await fetch(`${API_ROOT}/login/register/customer`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(payload),
        });

        if (res.status === 201 || res.ok) {
            alert("Registered successfully! Please log in.");
            form.reset();
            closeRegisterModal();
            openLoginModal();
        } else if (res.status === 409) {
            alert("Email already exists!");
        } else {
            const txt = await res.text();
            let msg = txt;
            try { const j = JSON.parse(txt); msg = j.message || j.Message || txt; } catch { }
            alert("Registration failed: " + msg);
        }
    } catch (err) {
        alert("Network error: " + err.message);
    }
});

// Forgot Password → Send OTP  (POINT TO /login/send-otp)
async function sendOtp() {
    const email = document.getElementById("email").value.trim();
    if (!email) { alert("Please enter your email address."); return; }

    try {
        const res = await fetch(`${API_ROOT}/login/send-otp`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ EmailOrPhone: email }),
        });
        if (res.ok) {
            alert("OTP sent to your email!");
            document.getElementById("otpSection").style.display = "block";
        } else {
            const t = await res.text();
            alert("Failed to send OTP. " + t);
        }
    } catch (err) {
        alert("Network error: " + err.message);
    }
}

// Verify OTP (optional if you wire it)
async function verifyOtp() {
    const email = document.getElementById("email").value.trim();
    const otp = document.getElementById("otp").value.trim();
    if (!email || !otp) { alert("Enter email and OTP."); return; }

    try {
        const res = await fetch(`${API_ROOT}/login/verify-otp`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ EmailOrPhone: email, OTP: otp }),
        });
        const result = await res.json().catch(() => ({}));
        if (res.ok && result.verified === true) {
            alert("OTP Verified!");
            closeEmailVerificationModal();
            document.getElementById("resetPasswordModal").style.display = "block";
        } else {
            alert("Invalid OTP. Please try again.");
        }
    } catch (err) {
        alert("Network error: " + err.message);
    }
}

// Reset Password  (POINT TO /login/reset-password)
document.getElementById("resetPasswordForm").addEventListener("submit", async function (e) {
    e.preventDefault();
    const newPassword = document.getElementById("newPassword").value.trim();
    const confirmPassword = document.getElementById("confirmPassword").value.trim();
    if (newPassword !== confirmPassword) { alert("Passwords do not match."); return; }

    try {
        const email = document.getElementById("email").value.trim();
        const res = await fetch(`${API_ROOT}/login/reset-password`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ EmailOrPhone: email, NewPassword: newPassword }),
        });
        const result = await res.json().catch(() => ({}));
        if (res.ok) {
            alert("Password reset successfully! Please log in.");
            closeResetPasswordModal();
            openLoginModal();
        } else {
            alert("Failed: " + (result.message || result.Message || "Please try again."));
        }
    } catch (err) {
        alert("Error: " + err.message);
    }
});

// --- GLOBAL EVENT LISTENERS ---
window.onclick = function (event) {
    if (event.target.classList.contains('modal')) {
        event.target.style.display = "none";
    }
};

// expose if used via inline onclick=
window.sendOtp = sendOtp;
window.verifyOtp = verifyOtp;
window.openLoginModal = openLoginModal;
window.closeLoginModal = closeLoginModal;
window.openRegisterModal = openRegisterModal;
window.closeRegisterModal = closeRegisterModal;
window.openEmailVerificationModal = openEmailVerificationModal;
window.closeEmailVerificationModal = closeEmailVerificationModal;
window.closeResetPasswordModal = closeResetPasswordModal;
window.togglePasswordVisibility = togglePasswordVisibility;
window.toggleResetPasswordVisibility = toggleResetPasswordVisibility;
window.renderAuthNav = renderAuthNav;  
window.logout = logout;
