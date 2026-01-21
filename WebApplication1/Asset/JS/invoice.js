// =====================
// GLOBAL STATE
// =====================
let selectedPaymentMethod = '';
let totalInvoiceAmount = 0;
let selectedServices = [];
let selectedProducts = [];
let currentCustomer = null; // { CustomerId, FullName, Phone }
let staffList = [];
let servicesList = [];
let productsList = [];
let _linkedAppointmentId = null;


// Retrieve appointmentId from URL or elsewhere on the invoice page
let appointmentId = getQueryParam('appointmentId');

// Store the AppointmentId in localStorage
if (appointmentId) {
    localStorage.setItem('appointmentId', appointmentId);
    console.log('AppointmentId stored in localStorage:', appointmentId);
} else {
    console.log('AppointmentId not found');
}

// Function to get query parameter from the URL
function getQueryParam(name) {
    const params = new URLSearchParams(window.location.search);
    return params.get(name);
}

// PAYMENT PAGE FUNCTIONS
// =====================
function showPaymentPage() {
    document.querySelectorAll('.page').forEach(page => page.classList.remove('active'));
    document.getElementById('paymentPage').classList.add('active');
    populatePaymentSummary();
}

function showBillingPage(invoiceId) {
    document.querySelectorAll('.page').forEach(page => page.classList.remove('active'));
    document.getElementById('billingPage').classList.add('active');
    loadInvoiceDetails(invoiceId);
}

// --- Last-created invoice helpers (GUID + Number) ---
function setLastInvoiceLocals(created) {
    try {
        localStorage.setItem("lastInvoiceId", created.InvoiceId);
        localStorage.setItem("lastInvoiceNumber", created.InvoiceNumber);
    } catch { }
}
function getLastInvoiceId() {
    return localStorage.getItem("lastInvoiceId");
}
function getLastInvoiceNumber() {
    return localStorage.getItem("lastInvoiceNumber");
}

// Always update by GUID id
async function updatePaymentMethod(invoiceId, method) {
    await fetch(`/api/invoices/${invoiceId}/update-payment-method`, {
        method: 'PATCH',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ paymentMethod: selectedPaymentMethod })
    });
}



function populatePaymentSummary() {
    const invoiceNumber = document.getElementById('invoiceNumber').value || 'New Invoice';
    const clientName = document.getElementById('clientName').value || 'Walk-in Customer';

    const servicesTotal = calculateServicesTotal();
    const productsTotal = calculateProductsTotal();
    const totalAmount = servicesTotal + productsTotal;
    totalInvoiceAmount = totalAmount;

    document.getElementById('paymentInvoiceNumber').textContent = invoiceNumber;
    document.getElementById('paymentClientName').textContent = clientName;
    document.getElementById('paymentServicesTotal').textContent = '₹' + servicesTotal.toFixed(2);
    document.getElementById('paymentProductsTotal').textContent = '₹' + productsTotal.toFixed(2);
    document.getElementById('paymentTotalAmount').textContent = '₹' + totalAmount.toFixed(2);
}


function selectPaymentMethod(method, event) {
    selectedPaymentMethod = method;

    document.querySelectorAll('.payment-option').forEach(option => option.classList.remove('active'));
    if (event) event.currentTarget.closest('.payment-option').classList.add('active');

    document.getElementById('paymentAmountSection').style.display = 'block';
    document.getElementById('selectedMethodTitle').textContent = `${method.charAt(0).toUpperCase() + method.slice(1)} Payment`;
    document.getElementById('paymentAmount').value = totalInvoiceAmount.toFixed(2);

    populatePaymentMethodDetails(method);
    document.getElementById('processPaymentBtn').disabled = true;
    validatePaymentAmount();
}


function selectUpiType(type) {
    document.getElementById('upiIdField').style.display = type === 'id' ? 'block' : 'none';
    document.getElementById('upiQrField').style.display = type === 'qr' ? 'block' : 'none';
}

function populatePaymentMethodDetails(method) {
    const detailsDiv = document.getElementById('paymentMethodDetails');

    switch (method) {
        case 'cash':
            detailsDiv.innerHTML = `
                        <div class="cash-details">
                            <p>💵 Cash Payment</p>
                            <label>Enter Cash Amount:</label>
                            <input type="number" id="cashAmount" placeholder="Enter amount" class="form-control" />
                            <button class="btn btn-primary mt-2" onclick="saveCashPayment()">Save</button>
                        </div>
                    `;
            break;

        case 'upi':
            detailsDiv.innerHTML = `
                        <div class="upi-details">
                            <p>🏦 UPI Payment</p>
                            <div class="upi-options">
                                <div class="upi-option" onclick="selectUpiType('id')">
                                    <input type="radio" name="upiType" value="id" id="upiId">
                                    <label for="upiId">UPI ID</label>
                                </div>
                                <div class="upi-option" onclick="selectUpiType('qr')">
                                    <input type="radio" name="upiType" value="qr" id="upiQr">
                                    <label for="upiQr">QR Code</label>
                                </div>
                            </div>

                            <!-- UPI ID Field (Initially Hidden) -->
                            <div id="upiIdField" class="form-group" style="display:none; margin-top:10px;">
                                <label>Salon UPI ID</label>
                                <input type="text" id="upiSalonVpa" value="9578765645@ybl" readonly class="form-control" />
                                <div class="form-group" style="margin-top:12px;">
                                    <label for="upiTransactionId">UPI Transaction ID (RRN/UTR)</label>
                                    <input type="text" id="upiTransactionId" placeholder="Enter UPI reference ID" class="form-control">
                                </div>

                                <button class="btn btn-primary mt-2"  onclick="saveUpiPayment('id')">Save</button>
                            </div>

                            <!-- Static QR Code (Initially Hidden) -->
                            <div id="upiQrField" style="display:none; margin-top:10px; text-align:center;">
                                <p>Scan QR Code to Pay</p>
                                <img src="../../../Asset/Images/salon_upi_qr.jpeg"
                                style="width:300px; height:400px; border:1px solid #ccc; border-radius:8px;"  />
                                <div class="form-group" style="margin-top:12px;">
                                    <label for="upiTransactionId">UPI Transaction ID (RRN/UTR)</label>
                                    <input type="text" id="upiTransactionId" placeholder="Enter UPI reference ID" class="form-control">
                                </div>

                                <button class="btn btn-primary mt-2" onclick="saveUpiPayment('qr')">Save</button>
                            </div>
                        </div>
                    `;
            break;
    }
}


function enableProcessPaymentButton() {
    document.getElementById('processPaymentBtn').disabled = false;
}

// Handle cash payment save
function saveCashPayment() {
    const amount = document.getElementById('cashAmount').value;
    if (!amount || amount <= 0) {
        alert("Please enter valid cash amount.");
        return;
    }

    alert("💵 Cash payment saved: ₹" + amount);
    enableProcessPaymentButton(); // Enable Process Payment button
}

// Handle UPI payment save
function saveUpiPayment(type) {
    if (type === 'id') {
        const upiId = document.getElementById('upiSalonVpa').value;
        const upiTransactionId = document.getElementById('upiTransactionId').value;  // Get UPI Transaction ID

        if (upiTransactionId) {
            alert("✅ UPI Payment saved with ID: " + upiId + " and Transaction ID: " + upiTransactionId);
            enableProcessPaymentButton(); // Enable Process Payment button
        } else {
            alert("✅ UPI Payment saved with ID: " + upiId + " (No Transaction ID provided)");
            enableProcessPaymentButton(); // Enable Process Payment button
        }
    } else if (type === 'qr') {
        const upiTransactionId = document.getElementById('upiTransactionId').value;
        if (upiTransactionId) {
            alert("✅ UPI Payment via QR saved. Transaction ID: " + upiTransactionId);
            enableProcessPaymentButton(); // Enable Process Payment button
        } else {
            alert("✅ UPI Payment via QR saved. (No Transaction ID provided)");
            enableProcessPaymentButton(); // Enable Process Payment button
        }
    }
}


function validatePaymentAmount() {
    document.getElementById('paymentAmount').addEventListener('input', validatePaymentAmount);
    const enteredAmount = parseFloat(amountInput.value) || 0;
    const processBtn = document.getElementById('processPaymentBtn');

    if (enteredAmount > 0 && enteredAmount <= totalInvoiceAmount * 2) { // Allow up to 2x for change scenarios
        processBtn.disabled = false;
        amountInput.style.borderColor = '#28a745'; // Green for valid input
    } else {
        processBtn.disabled = true;
        amountInput.style.borderColor = '#dc3545'; // Red for invalid input
    }
}


// Process payment and update PaymentStatus to "Completed"
// In your processPayment function, after successfully processing the payment:
async function processPayment() {
    const paymentAmount = parseFloat(document.getElementById('paymentAmount').value);

    if (!selectedPaymentMethod || !paymentAmount) {
        alert('Please select payment method and enter amount');
        return;
    }

    // Create payment record
    const paymentData = {
        invoiceNumber: document.getElementById('paymentInvoiceNumber').textContent,
        clientName: document.getElementById('paymentClientName').textContent,
        paymentMethod: selectedPaymentMethod,
        amount: paymentAmount,
        totalAmount: totalInvoiceAmount,
        timestamp: new Date().toISOString(),
        status: 'completed'
    };

    // Save payment (implement your save logic here)
    savePaymentData(paymentData);

    // ✅ Update payment method in backend
    const invoiceId = getLastInvoiceId();
    if (!invoiceId) {
        alert('Could not find the created invoice ID. Please create invoice again.');
        return;
    }

    await updatePaymentMethod(invoiceId, selectedPaymentMethod);

    await updatePaymentStatus(invoiceId);

    await loadPreviousInvoices();

    // Show success message
    alert(`Payment of ₹${paymentAmount.toFixed(2)} processed successfully via ${selectedPaymentMethod.toUpperCase()}!`);

    // Redirect to billing page and display details
    showBillingPage(invoiceId);  // Call the function to show the billing page
}

// Save payment logic (can be an API call or local storage saving)
function savePaymentData(paymentData) {
    // Implement your payment saving logic here
    console.log('Payment saved:', paymentData);
}

// Reset payment form after payment is processed
function resetPaymentForm() {
    selectedPaymentMethod = '';
    totalInvoiceAmount = 0;
    document.getElementById('paymentAmount').value = '';
    document.getElementById('paymentAmountSection').style.display = 'none';
    document.getElementById('processPaymentBtn').disabled = true;

    document.querySelectorAll('.payment-option').forEach(option => {
        option.classList.remove('active');
    });
}



// =====================
// BACK BUTTON
// =====================
function showMainPage() {
    // Hide all pages
    document.querySelectorAll('.page').forEach(page => {
        page.classList.remove('active');
    });

    // Show main page
    document.getElementById('mainPage').classList.add('active');
}


function validateServices(services) {
    return services.every(service => service.ServiceId && service.SubServiceId);
}


// =====================
// API BASES
// =====================
const INVOICE_API = '/api/invoices';
const APPT_API = '/api/appointments';
const API_BASE = INVOICE_API;

// =====================
// DATE HELPERS (LOCAL-SAFE)
// =====================
const pad = v => String(v).padStart(2, '0');
function toYMDLocal(d) {
    return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}
function fromYMD(ymd) {
    if (!ymd) return null;
    const [y, m, d] = ymd.split('-').map(Number);
    if (!y || !m || !d) return null;
    return new Date(y, m - 1, d, 0, 0, 0, 0);
}

// =====================
// GENERIC HELPERS
// =====================
function getQueryParam(name) {
    const params = new URLSearchParams(window.location.search);
    return params.get(name);
}

// ---- phone normalization: keep +91 if present, else last 10 digits ----
function normPhone(v) {
    if (!v) return '';
    const s = String(v).trim();
    if (s.startsWith('+')) return s.replace(/\s+/g, '');
    const d = s.replace(/\D+/g, '');
    if (d.length >= 10) return d.slice(-10);
    return d;
}

// ---- deep pickers for Appointment payloads (map ANY key to single clientPhone) ----
function pickDeepPhone(appt) {
    const c = appt?.Customer || appt?.client || appt?.customer || {};
    const candidates = [
        appt?.CustomerPhone, appt?.PhoneNumber, appt?.Phone, appt?.Mobile, appt?.MobileNo,
        appt?.MobileNumber, appt?.Contact, appt?.ContactNo, appt?.ContactNumber,
        appt?.CustomerContact, appt?.CustomerMobile, appt?.ClientPhone, appt?.ClientMobile,
        c.Phone, c.Mobile, c.MobileNo, c.ContactNo, c.ContactNumber
    ];
    const raw = candidates.find(v => v !== undefined && v !== null && String(v).trim() !== '');
    return normPhone(raw || '');
}
function pickDeepName(appt) {
    const c = appt?.Customer || appt?.client || appt?.customer || {};
    return (
        appt?.CustomerName || appt?.ClientName ||
        c.FullName || c.Name || c.CustomerName || ''
    );
}

// Single place to set + read the UI phone (clientPhone)
function setClientPhoneInput(value) {
    const el = document.getElementById('clientPhone');
    if (el) el.value = value || '';
}
function getClientPhoneInput() {
    return document.getElementById('clientPhone')?.value?.trim() || '';
}

// Resolve PlatformCustomer by phone using existing endpoint (Invoices API)
async function resolvePlatformCustomerByPhone(phone) {
    try {
        const r = await fetch(`${INVOICE_API}/customer/${encodeURIComponent(phone)}`);
        if (!r.ok) return null;
        return await r.json(); // { CustomerId, FullName, Phone, ... }
    } catch { return null; }
}

// Try to fetch PlatformCustomer by id (Invoices API)
async function fetchCustomerById(id) {
    try {
        const r = await fetch(`${INVOICE_API}/customer-by-id/${encodeURIComponent(id)}`);
        if (!r.ok) return null;
        return await r.json(); // { CustomerId, FullName, Phone }
    } catch { return null; }
}

// Optional fallback from Appointments API (if present on your backend)
async function fetchAppointmentCustomerByIdFromApptAPI(customerId) {
    try {
        const r = await fetch(`${APPT_API}/customer-by-id/${encodeURIComponent(customerId)}`);
        if (!r.ok) return null;
        return await r.json(); // expect { FullName, Phone, ... }
    } catch { return null; }
}

// =====================
// INIT
// =====================
document.addEventListener('DOMContentLoaded', initializeApp);

async function initializeApp() {
    try {
        // Single phone source of truth → clientPhone input
        // Date input: local-safe
        document.getElementById('invoiceDate').value = toYMDLocal(new Date());

        await Promise.all([
            loadServices(),
            loadProducts(),
            loadStaff(),
            loadStaffForSoldBy(),
            loadNextInvoiceNumber(),
            loadPreviousInvoices()
        ]);

        // Prefill from appointment (maps any backend phone key → #clientPhone)
        await prefillFromAppointmentIntoExistingFields();
    } catch (error) {
        console.error('Error initializing application:', error);
        showError('Failed to initialize application');
    }
}

// =====================
// LOADERS (catalog + invoices)
// =====================
async function loadServices() {
    try {
        const response = await fetch(`${API_BASE}/services`);
        if (!response.ok) throw new Error('Failed to load services');

        const raw = await response.json();
        const looksNested = Array.isArray(raw) && raw.some(s => Array.isArray(s.SubServices));
        if (looksNested) {
            servicesList = raw;
        } else {
            const map = new Map();
            for (const r of raw) {
                const key = r.ServiceId ?? 'unknown';
                if (!map.has(key)) {
                    map.set(key, {
                        ServiceId: r.ServiceId ?? null,
                        ServiceName: r.ServiceName ?? 'Service',
                        SubServices: []
                    });
                }
                map.get(key).SubServices.push({
                    SubServiceId: r.SubServiceId,
                    SubServiceName: r.SubServiceName ?? 'SubService',
                    Price: Number(r.Price ?? 0)
                });
            }
            servicesList = Array.from(map.values());
        }

        populateServicesDropdown();
    } catch (error) {
        console.error('Error loading services:', error);
        showError('Failed to load services');
    }
}

async function loadProducts() {
    try {
        const response = await fetch(`${API_BASE}/products`);
        if (!response.ok) throw new Error('Failed to load products');

        productsList = await response.json();
        populateProductsDropdown();
    } catch (error) {
        console.error('Error loading products:', error);
        showError('Failed to load products');
    }
}

async function loadStaff() {
    try {
        const response = await fetch(`${API_BASE}/staff`);
        if (!response.ok) throw new Error('Failed to load staff');

        staffList = await response.json();
        populateStaffDropdown();
    } catch (error) {
        console.error('Error loading staff:', error);
        showError('Failed to load staff');
    }
}


async function loadStaffForSoldBy() {
    try {
        const response = await fetch(`${API_BASE}/staff`);
        if (!response.ok) throw new Error('Failed to load staff for Sold By');

        staffList = await response.json();
        console.log("Staff API Response:", staffList);
        staffList.forEach(s => {
            console.log("StaffId:", s.StaffId, "Name:", s.FullName);
        });

        populateSoldByStaffDropdown();
    } catch (error) {
        console.error('Error loading staff for Sold By:', error);
        showError('Failed to load staff for Sold By');
    }
}


async function loadNextInvoiceNumber() {
    try {
        const response = await fetch(`${API_BASE}/next-number`);
        if (!response.ok) throw new Error('Failed to load invoice number');

        const data = await response.json();
        document.getElementById('invoiceNumber').value = data.InvoiceNumber;
    } catch (error) {
        console.error('Error loading invoice number:', error);
        showError('Failed to load invoice number');
    }
}

async function loadPreviousInvoices() {
    try {
        const response = await fetch(API_BASE);
        if (!response.ok) throw new Error('Failed to load invoices');
        const invoices = await response.json();
        updateInvoiceTable(invoices);
    } catch (error) {
        console.error('Error loading invoices:', error);
        showError('Failed to load invoices');
    }
}

// =====================
// APPOINTMENT → PREFILL (NAME + SINGLE PHONE + STAFF + SERVICES + DATE)
// =====================
async function prefillFromAppointmentIntoExistingFields() {
    const apptId = getQueryParam('appointmentId');
    if (!apptId) return;

    try {
        const res = await fetch(`${APPT_API}/${encodeURIComponent(apptId)}`);
        if (!res.ok) throw new Error('Failed to fetch appointment');
        const appt = await res.json();

        _linkedAppointmentId = appt.AppointmentId || appt.Id || null;

        // ---------- CUSTOMER: map ANY phone key → single clientPhone ----------
        const platformCustomerId =
            appt.CustomerId ?? appt.PlatformCustomerId ?? appt.Customer?.CustomerId ?? null;

        let fullName = pickDeepName(appt);
        let phone = pickDeepPhone(appt); // normalize to single phone format

        // Fallback 1: if phone missing, try Invoice API by CustomerId
        if ((!phone || phone.trim() === '') && platformCustomerId) {
            const fetched1 = await fetchCustomerById(platformCustomerId);
            if (fetched1) {
                phone = normPhone(fetched1.Phone || fetched1.Mobile || fetched1.MobileNo || fetched1.ContactNo || phone);
                if (!fullName) fullName = fetched1.FullName || fetched1.Name || fullName;
            }
        }

        // Fallback 2: if still missing, try Appointments API helper by CustomerId (if available)
        if ((!phone || phone.trim() === '') && platformCustomerId) {
            const fetched2 = await fetchAppointmentCustomerByIdFromApptAPI(platformCustomerId);
            if (fetched2) {
                phone = normPhone(fetched2.Phone || fetched2.Mobile || fetched2.MobileNo || fetched2.ContactNo || phone);
                if (!fullName) fullName = fetched2.FullName || fetched2.Name || fullName;
            }
        }

        // Set unified state + UI
        currentCustomer = {
            CustomerId: platformCustomerId || null,
            FullName: fullName || '',
            Phone: phone || '' // single phone truth
        };
        setClientPhoneInput(currentCustomer.Phone);
        document.getElementById('clientName').value = currentCustomer.FullName || '';
        updateClientDisplay();

        // ---------- STAFF preselect ----------
        const sel = document.getElementById('stylist');
        let staffId = appt.AssignedStaffId ?? null;
        const apptServices =
            appt.AppointmentServices || appt.Services || appt.ServiceLines || [];
        if (!staffId && apptServices.length) {
            const firstWithStaff = apptServices.find(s => s.AssignedStaffId);
            if (firstWithStaff) staffId = firstWithStaff.AssignedStaffId;
        }
        if (staffId) {
            sel.value = String(staffId);
        } else {
            const staffNameFromLine =
                (apptServices.find(s => s.Staff && s.Staff.FullName)?.Staff?.FullName) || null;
            const candidateName = appt.StaffName || appt.StaffNames || staffNameFromLine || '';
            if (candidateName) {
                const match = (staffList || []).find(
                    s => (s.FullName || '').toLowerCase().trim() === String(candidateName).toLowerCase().trim()
                );
                if (match) sel.value = String(match.StaffId);
            }
        }

        // ---------- Services → Selected list ----------
        function resolveSvcFromMaster(serviceId, subServiceId) {
            for (const svc of servicesList) {
                if (svc.ServiceId === serviceId) {
                    if (subServiceId && Array.isArray(svc.SubServices)) {
                        const sub = svc.SubServices.find(x => x.SubServiceId === subServiceId);
                        if (sub) return { name: `${svc.ServiceName} - ${sub.SubServiceName}`, price: Number(sub.Price || 0) };
                    }
                    return { name: svc.ServiceName, price: 0 };
                }
            }
            return { name: 'Service', price: 0 };
        }

        selectedServices = (apptServices || []).map(s => {
            const appointmentServiceId = s.Id || s.AppointmentServiceId || null;
            const serviceId = s.ServiceId || (s.Service && s.Service.ServiceId) || null;
            const subServiceId = s.SubServiceId || null;

            let name =
                s.ServiceName ||
                (s.Service && s.Service.ServiceName) ||
                s.SubServiceName ||
                null;

            let price = Number(
                (s.PriceAtBooking !== undefined ? s.PriceAtBooking : null) ??
                (s.Price !== undefined ? s.Price : null) ?? 0
            );

            if (!name) {
                const resolved = resolveSvcFromMaster(serviceId, subServiceId);
                name = resolved.name;
                if (!price) price = resolved.price;
            }

            return { appointmentServiceId, serviceId, subServiceId, name, price, gstRate: 18 };
        });

        updateServicesDisplay();

        // ---------- Appointment date → invoice date (LOCAL-SAFE) ----------
        const when = appt.BookingDate || appt.AppointmentDate || appt.Date || '';
        if (when) {
            let d;
            if (/^\d{4}-\d{2}-\d{2}$/.test(when)) {
                d = fromYMD(when);
            } else {
                const tmp = new Date(when);
                if (!Number.isNaN(tmp.getTime())) d = tmp;
            }
            if (d) document.getElementById('invoiceDate').value = toYMDLocal(d);
        }
    } catch (e) {
        console.error(e);
        showError('Could not load appointment details.');
    }
}

// =====================
// CLIENT DISPLAY SUMMARY (uses single phone source)
// =====================
function updateClientDisplay() {
    const phone = getClientPhoneInput() || 'Not provided';
    const name = document.getElementById('clientName').value || 'Not provided';

    document.getElementById('displayPhone').textContent = phone;
    document.getElementById('displayName').textContent = name;

    const services = selectedServices.map(service => service.name).join(', ');
    const sumServices = document.getElementById('sumServices');
    if (sumServices) sumServices.textContent = services || 'No services selected';
}

// =====================
// DROPDOWNS
// =====================
function populateServicesDropdown() {
    const dropdown = document.getElementById('servicesDropdown');
    dropdown.innerHTML = '<option value="">Select a service to add...</option>';

    (servicesList || []).forEach(service => {
        const subs = Array.isArray(service.SubServices) ? service.SubServices : [];
        subs.forEach(subService => {
            const option = document.createElement('option');
            option.value = JSON.stringify({
                serviceId: service.ServiceId ?? null,
                subServiceId: subService.SubServiceId,
                name: `${service.ServiceName ?? 'Service'} - ${subService.SubServiceName ?? 'SubService'}`,
                price: Number(subService.Price ?? 0)
            });
            option.textContent = `${service.ServiceName ?? 'Service'} - ${subService.SubServiceName ?? 'SubService'} - ₹${Number(subService.Price ?? 0)}`;
            dropdown.appendChild(option);
        });
    });
}

function populateProductsDropdown() {
    const dropdown = document.getElementById('productsDropdown');
    if (!dropdown) return;

    dropdown.innerHTML = '<option value="">Select a product to add...</option>';
    (productsList || []).forEach(product => {
        const option = document.createElement('option');
        option.value = JSON.stringify({
            productId: product.ProductId,
            name: product.Name,
            price: product.Price,
            stockQuantity: product.StockQuantity
        });
        option.textContent = `${product.Name} - ₹${product.Price} (Stock: ${product.StockQuantity})`;
        dropdown.appendChild(option);
    });
}

function populateStaffDropdown() {
    const dropdown = document.getElementById('stylist');
    dropdown.innerHTML = '<option value="">Select</option>';
    (staffList || []).forEach(staff => {
        const option = document.createElement('option');
        option.value = staff.StaffId;
        option.textContent = staff.FullName;
        dropdown.appendChild(option);
    });
}

function populateSoldByStaffDropdown() {
    const dropdown = document.getElementById('productsoldBy');
    dropdown.innerHTML = '<option value="">Select Sold By</option>';

    staffList.forEach(staff => {
        const option = document.createElement('option');
        option.value = staff.StaffId;
        option.textContent = staff.FullName;
        console.log("Dropdown option added => StaffId:", staff.StaffId, " Name:", staff.FullName);
        dropdown.appendChild(option);
    });
}
// Product Sold By dropdown change
document.getElementById("productsoldBy").addEventListener("change", function () {
    let selectedProductStaffId = this.value || null;
    if (selectedProductStaffId) {
        console.log("Selected ProductStaffId:", selectedProductStaffId);
    } else {
        console.log("No ProductStaffId selected");
    }
});

// Stylist dropdown change
document.getElementById("stylist").addEventListener("change", function () {
    let selectedStylistId = this.value || null;
    if (selectedStylistId) {
        console.log("✅ Selected StylistId:", selectedStylistId);
    } else {
        console.log("⚠️ No Stylist selected");
    }
});


// =====================
// ADD/REMOVE LINES
// =====================
function addServiceFromDropdown() {
    const dropdown = document.getElementById('servicesDropdown');
    const val = dropdown.value;
    if (!val) return;

    const svc = JSON.parse(val);
    const stylistId = document.getElementById('stylist').value; // Get selected stylist ID
    const exists = selectedServices.find(s =>
        s.serviceId === svc.serviceId && s.subServiceId === svc.subServiceId
    );
    if (exists) {
        showError('This service is already added!');
        dropdown.value = '';
        return;
    }

    selectedServices.push({
        appointmentServiceId: null,
        serviceId: svc.serviceId,
        subServiceId: svc.subServiceId,
        name: svc.name,
        price: svc.price,
        gstRate: 18,
        staffId: stylistId  // Add the StaffId for the service
    });

    dropdown.value = '';
    updateServicesDisplay();
}

function addProductFromDropdown() {
    const dropdown = document.getElementById('productsDropdown');
    const val = dropdown.value;
    if (!val) return;

    const pd = JSON.parse(val);
    const stylistId = document.getElementById('productsoldBy').value;
    const exists = selectedProducts.find(p => p.productId === pd.productId);
    if (exists) {
        showError('This product is already added!');
        dropdown.value = '';
        return;
    }

    const newLine = {
        productId: pd.productId,
        name: pd.name,
        price: pd.price,
        quantity: 1,
        gstRate: 18,
        staffId: stylistId
    };

    selectedProducts.push(newLine);
    dropdown.value = '';
    updateProductsDisplay();

    // ✅ immediately minus 1 qty from inventory
    (async () => {
        try {
            await _invAdjustSale(pd.productId, 1, pd.price);
        } catch {
            // rollback UI if API failed
            selectedProducts = selectedProducts.filter(p => p.productId !== pd.productId);
            updateProductsDisplay();
        }
    })();
}



function removeService(index) { selectedServices.splice(index, 1); updateServicesDisplay(); }
function removeProduct(index) {
    const line = selectedProducts[index];
    if (!line) return;

    selectedProducts.splice(index, 1);
    updateProductsDisplay();

    (async () => {
        try {
            await _invRestore(line.productId, Number(line.quantity) || 1, 'Product removed from invoice');
        } catch {
            // rollback if restore fails
            selectedProducts.splice(index, 0, line);
            updateProductsDisplay();
        }
    })();
}

function updateProductQuantity(index, q) {
    const oldQty = Number(selectedProducts[index].quantity) || 1;
    const newQty = Math.max(1, parseInt(q) || 1);
    if (newQty === oldQty) return;

    selectedProducts[index].quantity = newQty;
    updateProductsDisplay();

    const delta = newQty - oldQty;
    (async () => {
        try {
            if (delta > 0) {
                await _invAdjustSale(selectedProducts[index].productId, delta, selectedProducts[index].price);
            } else {
                await _invRestore(selectedProducts[index].productId, Math.abs(delta), 'Quantity reduced in invoice');
            }
        } catch {
            selectedProducts[index].quantity = oldQty; // rollback if API fails
            updateProductsDisplay();
        }
    })();
}


// ====== NEW: price editing helpers ======
function sanitizeMoney(v) {
    let n = parseFloat(String(v).replace(/[^\d.]/g, ''));
    if (Number.isNaN(n) || n < 0) n = 0;
    return Math.round(n * 100) / 100; // 2 decimals
}

function updateServicePrice(index, val) {
    selectedServices[index].price = sanitizeMoney(val);
    updateServicesDisplay();
}

function updateProductPrice(index, val) {
    selectedProducts[index].price = sanitizeMoney(val);
    updateProductsDisplay();
}

// =====================
// DISPLAY
// =====================
function updateServicesDisplay() {
    const wrap = document.getElementById('servicesDisplay');
    const list = document.getElementById('servicesListDisplay');
    const total = document.getElementById('servicesTotalDisplay');

    if (!list || !total) return;

    if (selectedServices.length === 0) {
        if (wrap) wrap.style.display = 'none';
        list.innerHTML = '';
        total.innerHTML = 'Total: ₹0.00';
        return;
    }

    if (wrap) wrap.style.display = 'block';

    let html = '';
    let sum = 0;

    selectedServices.forEach((s, i) => {
        const price = Number(s.price) || 0;
        sum += price;

        html += `
      <div class="service-item" style="display:flex;align-items:center;gap:10px;justify-content:space-between">
        <span class="service-name" style="flex:1 1 auto">${s.name}</span>

        <!-- Editable Price -->
        <div style="display:flex;align-items:center;gap:6px">
          <label style="font-size:12px;opacity:.7">Price</label>
          <input type="number" min="0" step="0.01"
                 value="${price.toFixed(2)}"
                 oninput="updateServicePrice(${i}, this.value)"
                 onblur="this.value = (Number(this.value)||0).toFixed(2)"
                 style="width:88px;text-align:right">
        </div>

        <button class="remove-service" onclick="removeService(${i})" title="Remove">×</button>
      </div>`;
    });

    list.innerHTML = html;
    total.innerHTML = `Total: ₹${sum.toFixed(2)}`;
}


function updateProductsDisplay() {
    const wrap = document.getElementById('productsDisplay');
    const list = document.getElementById('productsListDisplay');
    const total = document.getElementById('productsTotalDisplay');

    if (!list || !total) return;

    if (selectedProducts.length === 0) {
        if (wrap) wrap.style.display = 'none';
        list.innerHTML = '';
        total.innerHTML = 'Total: ₹0.00';
        return;
    }

    if (wrap) wrap.style.display = 'block';

    let html = '', sum = 0;
    selectedProducts.forEach((p, i) => {
        const qty = Number(p.quantity) || 1;
        const unit = Number(p.price) || 0;
        const line = unit * qty;
        sum += line;

        html += `
      <div class="product-item" style="display:flex;align-items:center;gap:10px;justify-content:space-between">
        <span class="product-name" style="flex:1 1 auto">${p.name}</span>

        <!-- Qty -->
        <div style="display:flex;align-items:center;gap:6px">
          <label style="font-size:12px;opacity:.7">Qty</label>
          <input type="number" min="1" value="${qty}"
                 onchange="updateProductQuantity(${i}, this.value)"
                 style="width:64px;text-align:right">
        </div>

        <!-- Editable Unit Price -->
        <div style="display:flex;align-items:center;gap:6px">
          <label style="font-size:12px;opacity:.7">Price</label>
          <input type="number" min="0" step="0.01"
                 value="${unit.toFixed(2)}"
                 oninput="updateProductPrice(${i}, this.value)"
                 onblur="this.value = (Number(this.value)||0).toFixed(2)"
                 style="width:88px;text-align:right">
        </div>

        <!-- Line Total -->
        <span class="product-price" style="width:110px;text-align:right">₹${line.toFixed(2)}</span>

        <button class="remove-product" onclick="removeProduct(${i})" title="Remove">×</button>
      </div>`;
    });

    list.innerHTML = html;
    total.innerHTML = `Total: ₹${sum.toFixed(2)}`;
}

// =====================
// SAVE INVOICE
// =====================
async function createNewInvoice() {
    // Reset single phone field + state
    setClientPhoneInput('');
    document.getElementById('clientName').value = '';
    selectedServices = [];
    selectedProducts = [];
    currentCustomer = null;
    _linkedAppointmentId = null;

    updateClientDisplay();
    updateServicesDisplay();
    updateProductsDisplay();

    await loadNextInvoiceNumber();
}

let selectedProductStaffId = null;
document.addEventListener("DOMContentLoaded", () => {
    const soldByDropdown = document.getElementById("productsoldBy");

    if (soldByDropdown) {
        soldByDropdown.addEventListener("change", function () {
            selectedProductStaffId = this.value || null;
            console.log("Selected ProductStaffId set to:", selectedProductStaffId);
            if (selectedProductStaffId)
                alert("Product Sold By Staff ID: " + selectedProductStaffId);
            else
                alert("No Sold By staff selected");
        });
    } else {
        console.warn("Sold By dropdown not found at script load time!");
    }
});


// --- INVENTORY ADJUST HELPERS (Sale = minus stock, Added = add back) ---
async function _invAdjustSale(productId, qty, unitPrice) {
    try {
        const res = await fetch(`/api/Product/${encodeURIComponent(productId)}/stock`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                Quantity: Number(qty) || 0,
                Operation: 'Sale',          // minus stock
                Notes: 'Selected in invoice',
                IsSale: true,
                SalePrice: Number(unitPrice) || 0
            })
        });
        if (!res.ok) throw new Error(await res.text());
    } catch (e) {
        console.error('Inventory decrement failed:', e);
        showError('Stock update failed. Try again.');
        throw e;
    }
}

async function _invRestore(productId, qty, reason) {
    try {
        const res = await fetch(`/api/Product/${encodeURIComponent(productId)}/stock`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                Quantity: Number(qty) || 0,
                Operation: 'Added',         // add back stock
                Notes: reason || 'Removed from invoice',
                IsSale: false,
                SalePrice: null
            })
        });
        if (!res.ok) throw new Error(await res.text());
    } catch (e) {
        console.error('Inventory restore failed:', e);
        showError('Stock rollback failed. Please refresh inventory.');
        throw e;
    }
}



async function saveInvoice() {
    const stylistId = document.getElementById('stylist').value;

    if (!currentCustomer || !currentCustomer.CustomerId) {
        showError('Please search/select a valid customer before saving.');
        return;
    }

    const hasServices = selectedServices.length > 0;
    const hasProducts = selectedProducts.length > 0;
    if (!hasServices && !hasProducts) {
        showError('Please add at least one service or product.');
        return;
    }

    // Build payload
    const invoiceData = {
        CustomerId: currentCustomer.CustomerId,
        AppointmentId: _linkedAppointmentId,
        PaymentMethod: selectedPaymentMethod || null,
        Notes: document.getElementById('notes')?.value || null,
        Services: selectedServices.map(s => ({
            AppointmentServiceId: s.appointmentServiceId ?? null,
            ServiceId: s.serviceId ?? null,
            SubServiceId: s.subServiceId ?? null,
            StaffId: s.staffId || stylistId,
            PriceAtBooking: s.price,
            GstRatePercent: s.gstRate,
            QuickAddServices: s.quickAddServices || null
        })),
        Products: selectedProducts.map(p => ({
            ProductId: p.productId,
            ProductStaffId: selectedProductStaffId,
            Quantity: p.quantity,
            UnitPrice: p.price,
            GstRatePercent: p.gstRate
        })),
        CreatedBy: 'C25EBF1E-41B9-4C70-8633-946608EFDCED'
    };

    alert("Selected ProductStaffId: " + selectedProductStaffId);
    console.log("Selected ProductStaffId:", selectedProductStaffId);

    try {
        const response = await fetch(INVOICE_API, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(invoiceData)
        });

        await handleResponse(response);

        const createdInvoice = await response.json();
        console.log('Invoice created:', createdInvoice);

        // ✅ store both for later steps
        setLastInvoiceLocals(createdInvoice);

        // Update payment summary UI
        document.getElementById('paymentInvoiceNumber').textContent = createdInvoice.InvoiceNumber;
        document.getElementById('paymentClientName').textContent =
            (currentCustomer?.FullName || document.getElementById('clientName').value || 'Walk-in Customer');

        populatePaymentSummary();

        alert('Invoice created successfully! Proceed to payment.');
        showPaymentPage();
        loadPreviousInvoices();

    } catch (error) {
        console.error('Error creating invoice:', error);
        showError(`Failed to create invoice: ${error.message}`);
    }
}


// =====================
// Helpers for mapping
// =====================

function mapServices(services, stylistId) {
    return services.map(s => ({
        ServiceId: s.serviceId || null,
        SubServiceId: s.subServiceId || null,
        StaffId: s.staffId || stylistId,
        PriceAtBooking: s.price,
        GstRatePercent: s.gstRate,
        QuickAddServices: s.quickAddServices || null   // optional
    }));
}

function mapProducts(products, stylistId) {
    return products.map(p => ({
        ProductId: p.productId,
        ProductStaffId: p.staffId || null,             // optional
        Quantity: p.quantity,
        UnitPrice: p.price,
        GstRatePercent: p.gstRate
    }));
}

async function updatePaymentStatus(invoiceId) {
    const paymentData = {
        PaymentStatus: 'Completed'  // Ensure this is passed correctly
    };

    try {
        const response = await fetch(`/api/invoices/${invoiceId}/update-payment-status`, {
            method: 'PATCH',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(paymentData)
        });

        if (!response.ok) {
            throw new Error('Failed to update payment status');
        }

        console.log('Payment status updated to Completed');
    } catch (error) {
        console.error('Error updating payment status:', error);
        throw error;  // Rethrow the error to handle it in the calling function
    }
}



function createInvoiceData(stylistId) {
    return {
        CustomerId: currentCustomer.CustomerId,
        AppointmentId: _linkedAppointmentId,
        Services: mapServices(selectedServices, stylistId),
        Products: mapProducts(selectedProducts, stylistId),
        Notes: document.getElementById('notes').value, // Add Notes to the invoice data
        CouponCode: '',  // Or remove if not required
        TokenPaid: 0,    // Default value
        CreatedBy: 'C25EBF1E-41B9-4C70-8633-946608EFDCED'  // Default value, consider dynamic value
    };
}


function clean(obj) {
    return Object.fromEntries(Object.entries(obj).filter(([_, v]) => v !== null && v !== undefined));
}


function calculateServicesTotal() {
    return (selectedServices || []).reduce((sum, s) => sum + (Number(s.price) || 0), 0);
}

function calculateProductsTotal() {
    return (selectedProducts || []).reduce((sum, p) => {
        const qty = Number(p.quantity) || 1;
        const price = Number(p.price) || 0;
        return sum + qty * price;
    }, 0);
}


function mapServices(services, stylistId) {
    return services.map(s => {
        const line = {
            StaffId: s.staffId || stylistId,  // Use the service-specific StaffId
            PriceAtBooking: s.price,
            GstRatePercent: s.gstRate
        };

        // Send AppointmentServiceId ONLY if it’s a real integer
        if (s.serviceId && s.subServiceId) {
            line.ServiceId = s.serviceId;
            line.SubServiceId = s.subServiceId;
        } else {
            line.ServiceId = s.ServiceId || null;
            line.SubServiceId = s.SubServiceId || null;
        }

        return clean(line);
    });
}

function mapProducts(products, stylistId) {
    return products.map(p => ({
        ProductId: p.productId,
        StaffId: p.staffId || stylistId,  // Use the product-specific StaffId
        Quantity: p.quantity,
        UnitPrice: p.price,
        GstRatePercent: p.gstRate
    }));
}


async function handleResponse(response) {
    if (!response.ok) {
        const errorText = await response.text();
        try {
            const errorData = JSON.parse(errorText);
            throw new Error(errorData.Message || `Server error: ${response.status}`);
        } catch (err) {
            throw new Error(`Server error: ${response.status} - ${errorText}`);
        }
    }
}


// =====================
// PREVIOUS INVOICES TABLE
// =====================
function updateInvoiceTable(invoices) {
    const tableBody = document.getElementById('invoiceTableBody');
    if (!tableBody) return;

    let tableHTML = '';
    invoices.forEach(invoice => {
        console.log(invoice);
        let dateStr = '';
        if (typeof invoice.InvoiceDate === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(invoice.InvoiceDate)) {
            const d = fromYMD(invoice.InvoiceDate);
            // Format date as dd-mm-yyyy
            dateStr = d ? `${pad(d.getDate())}-${pad(d.getMonth() + 1)}-${d.getFullYear()}` : invoice.InvoiceDate;
        } else {
            const d = new Date(invoice.InvoiceDate);

            dateStr = isNaN(d) ? '' : `${pad(d.getDate())}-${pad(d.getMonth() + 1)}-${d.getFullYear()}`;
        }

        const statusClass = String(invoice.PaymentStatus || '').toLowerCase() === 'paid' ? 'status-paid' : 'status-pending';
        const servicesText = Array.isArray(invoice.Services) ? invoice.Services.join(', ') : 'N/A';
        const notesText = invoice.Notes || 'No notes available';

        tableHTML += `
      <tr>
       <td>${invoice.InvoiceNumber}</td>
        <td>${dateStr}</td>  
        <td>${invoice.CustomerName}</td>
        <td>${servicesText}</td>
        <td>₹${invoice.TotalAmount}</td>
        <td>${notesText}</td>  <!-- Added Notes Column -->
        <td><span class="status-badge ${statusClass}">${invoice.PaymentStatus}</span></td>
        <td>
          <button class="btn btn-secondary" style="padding:5px 10px;font-size:12px;" onclick="viewInvoice('${invoice.InvoiceId}')">View</button>
        </td>
      </tr>`;
    });
    tableBody.innerHTML = tableHTML;
}


async function viewInvoice(invoiceId) {
    try {
        const response = await fetch(`${API_BASE}/${invoiceId}`);
        if (!response.ok) throw new Error('Failed to load invoice details');

        const invoice = await response.json();
        console.log(invoice);

        // Fetch Staff Name for each product in the invoice
        const staffNames = await Promise.all(invoice.ProductLines.map(async (product) => {
            if (product.ProductStaffId) {
                const staffResponse = await fetch(`${API_BASE}/staff/${product.ProductStaffId}`);
                if (staffResponse.ok) {
                    const staff = await staffResponse.json();
                    return staff.FullName;
                }
            }
            return 'Staff Not Found';  // Default if no staff found
        }));

        const services = (invoice.ServiceLines || []).map(s => s.ServiceName).join(', ');
        const products = (invoice.ProductLines || []).map((p, index) => `${p.ProductName} (${p.Quantity}) - Sold By: ${staffNames[index]}`).join(', ');

        let dateStr = '';
        if (typeof invoice.InvoiceDate === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(invoice.InvoiceDate)) {
            const d = new Date(invoice.InvoiceDate);
            dateStr = d ? `${pad(d.getDate())}-${pad(d.getMonth() + 1)}-${d.getFullYear()}` : invoice.InvoiceDate;

        } else {
            const d = new Date(invoice.InvoiceDate);
            dateStr = isNaN(d) ? '' : `${pad(d.getDate())}-${pad(d.getMonth() + 1)}-${d.getFullYear()}`;
        }

        alert(`Invoice Details:\n
Invoice Number: ${invoice.InvoiceNumber}
Date: ${dateStr}
Services: ${services}
Products: ${products}
Subtotal: ₹${invoice.SubTotal}
Total: ₹${invoice.TotalAmount}`);
    } catch (error) {
        console.error('Error viewing invoice:', error);
        showError('Failed to load invoice details');
    }
}

// =====================
// PAGE NAV
// =====================
function showPreviousInvoices() {
    document.getElementById('mainPage').classList.remove('active');
    document.getElementById('previousInvoicesPage').classList.add('active');
}
function showMainPage() {
    document.getElementById('previousInvoicesPage').classList.remove('active');
    document.getElementById('mainPage').classList.add('active');
}

// =====================
// EVENTS (single phone field only)
// =====================
// WHEN USER LEAVES PHONE FIELD → lookup customer by that phone via Invoice API
document.getElementById('clientPhone').addEventListener('blur', searchCustomerByPhone);
// While typing → keep display in sync (single source)
document.getElementById('clientPhone').addEventListener('input', () => {
    // keep currentCustomer.Phone in sync as user types (optional)
    if (currentCustomer) currentCustomer.Phone = normPhone(getClientPhoneInput());
    updateClientDisplay();
});
document.getElementById('clientName').addEventListener('input', updateClientDisplay);

// Manual search by phone (uses clientPhone only)
async function searchCustomerByPhone() {
    const phoneRaw = getClientPhoneInput();
    const phone = normPhone(phoneRaw);
    if (!phone) return;

    try {
        const response = await fetch(`${API_BASE}/customer/${encodeURIComponent(phone)}`);
        if (response.ok) {
            currentCustomer = await response.json(); // expect { CustomerId, FullName, Phone }
            // unify to our single phone field
            currentCustomer.Phone = normPhone(currentCustomer.Phone || phone);
            setClientPhoneInput(currentCustomer.Phone);
            document.getElementById('clientName').value = currentCustomer.FullName || '';
            updateClientDisplay();
        } else if (response.status === 404) {
            // Clear selection but keep whatever user typed
            currentCustomer = null;
            // name can be typed manually
        } else {
            throw new Error('Failed to search customer');
        }
    } catch (error) {
        console.error('Error searching customer:', error);
        showError('Failed to search customer');
    }
}


// Fetch Invoice Details based on the InvoiceId (GUID)
async function loadInvoiceDetails(invoiceId) {
    try {
        const response = await fetch(`/api/invoices/invoice-details/${invoiceId}`);
        if (!response.ok) {
            throw new Error('Failed to load invoice details');
        }
        const invoiceData = await response.json();

        // Populate Invoice Date and Invoice Number
        document.getElementById('invoiceDateDisplay').textContent = `📅 ${invoiceData.InvoiceDate}`;
        document.getElementById('invoiceNumberDisplay').textContent = `Invoice Number : ${invoiceData.InvoiceNumber}`;

        // Populate Customer Details
        document.getElementById('customerName').textContent = invoiceData.CustomerName;
        document.getElementById('customerPhone').textContent = invoiceData.CustomerPhone;
        document.getElementById('paymentMethod').textContent = invoiceData.PaymentMethod;

        // Populate Services Provided
        const servicesList = document.getElementById('servicesList');
        servicesList.innerHTML = ''; // Clear existing data
        invoiceData.Services.forEach(service => {
            const serviceItem = document.createElement('div');
            serviceItem.classList.add('service-item');
            serviceItem.textContent = `${service.ServiceName} - ₹${service.PriceAtBooking.toFixed(2)}`;
            servicesList.appendChild(serviceItem);
        });

        // Populate Products Purchased
        const productsList = document.getElementById('productsList');
        productsList.innerHTML = ''; // Clear existing data
        invoiceData.Products.forEach(product => {
            const productItem = document.createElement('div');
            productItem.classList.add('product-item');
            productItem.textContent = `${product.ProductName} (Qty: ${product.Quantity}) - ₹${(product.UnitPrice * product.Quantity).toFixed(2)}`;
            productsList.appendChild(productItem);
        });

        // Populate Total Amount
        document.getElementById('servicesSubtotal').textContent = `₹${invoiceData.ServicesSubtotal.toFixed(2)}`;
        document.getElementById('productsSubtotal').textContent = `₹${invoiceData.ProductsSubtotal.toFixed(2)}`;
        document.getElementById('totalAmount').textContent = `₹${invoiceData.TotalAmount.toFixed(2)}`;

    } catch (error) {
        console.error('Error loading invoice details:', error);
        alert('Failed to load invoice details');
    }
}

// Get InvoiceId from the query parameter (not Invoice Number)
window.onload = () => {
    const invoiceId = getQueryParam('invoiceId');  // This should be a GUID
    if (invoiceId) {
        loadInvoiceDetails(invoiceId); // Fetch details based on the GUID
    } else {
        console.log('Invoice ID is missing.');
    }
};

// Export to PDF functionality
document.addEventListener('DOMContentLoaded', function () {
    const exportBtn = document.getElementById('exportPdfBtn');

    if (exportBtn) {
        exportBtn.addEventListener('click', function () {
            // Get the billing container
            const billingContainer = document.querySelector('.confirmation-container');

            if (!billingContainer) {
                alert('Billing information not found!');
                return;
            }

            // Hide the export button before printing
            const exportButtonContainer = document.querySelector('.export-button-container');
            if (exportButtonContainer) {
                exportButtonContainer.style.display = 'none';
            }

            // Get invoice details for filename
            const invoiceNumber = document.getElementById('invoiceNumberDisplay')?.textContent.replace('Invoice Number:', '').trim() || 'INV001';
            const customerName = document.getElementById('customerName')?.textContent.trim() || 'Customer';

            // Store original title
            const originalTitle = document.title;

            // Set document title for PDF filename
            document.title = `Invoice_${invoiceNumber}_${customerName}`;

            // Trigger print dialog
            window.print();

            // Restore original title
            document.title = originalTitle;

            // Show the export button again after print dialog closes
            setTimeout(function () {
                if (exportButtonContainer) {
                    exportButtonContainer.style.display = 'block';
                }
            }, 100);
        });
    }
});

// Alternative: If you want to add it to your existing billing.js file
// You can use this standalone function:
function exportBillingToPDF() {
    const exportButtonContainer = document.querySelector('.export-button-container');

    if (exportButtonContainer) {
        exportButtonContainer.style.display = 'none';
    }

    const invoiceNumber = document.getElementById('invoiceNumberDisplay')?.textContent.replace('Invoice Number:', '').trim() || 'INV001';
    const customerName = document.getElementById('customerName')?.textContent.trim() || 'Customer';
    const originalTitle = document.title;

    document.title = `Invoice_${invoiceNumber}_${customerName}`;
    window.print();
    document.title = originalTitle;

    setTimeout(function () {
        if (exportButtonContainer) {
            exportButtonContainer.style.display = 'block';
        }
    }, 100);
}
// =====================
// TOASTS
// =====================
function showError(msg) { alert(msg); }
function showSuccess(msg) { alert(msg); }