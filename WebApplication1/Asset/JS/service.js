// === Configuration ===
// Dynamically construct the API root URL based on the current domain
const API_ROOT = `${window.location.origin}/api`;  // This gets the root URL of the current domain
const BASE_URL = `${ API_ROOT }/admin/services`;   // Your specific API path for services

// DOM Elements
const tableBody = document.getElementById('serviceTableBody');
const pageInfo = document.getElementById('pageInfo');
const prevBtn = document.getElementById('prevBtn');
const nextBtn = document.getElementById('nextBtn');

// Edit Modal References
const editModal = document.getElementById('editServiceModal');
const editForm = document.getElementById('editServiceForm');
const editServiceId = document.getElementById('editServiceId');
const editSubServiceId = document.getElementById('editSubServiceId');
const editSubName = document.getElementById('editSubserviceName');
const editSubPrice = document.getElementById('editServicePrice');
const editSubDuration = document.getElementById('editServiceDuration');
const editSubDesc = document.getElementById('editServiceDescription');
const editSubStatus = document.getElementById('editServiceStatus');

// Add Service Modal References
const addServiceModal = document.getElementById('addServiceModal');
const addServiceForm = document.getElementById('addServiceForm');
const newServiceName = document.getElementById('serviceName');

// Add Subservice Modal References
const addSubServiceModal = document.getElementById('addSubserviceModal');
const addSubserviceForm = document.getElementById('addSubserviceForm');

let allServices = [];
let currentPage = 1;
const itemsPerPage = 5;

document.addEventListener('DOMContentLoaded', () => {
    loadServiceData();
});

// === Load All Services from API ===
function loadServiceData() {
    fetch(BASE_URL)  // Using the dynamic BASE_URL
        .then(res => res.json())
        .then(data => {
            allServices = data;
            renderTablePage(currentPage);
        });
}

// === Render Table with Pagination ===
function renderTablePage(page) {
    const start = (page - 1) * itemsPerPage;
    const end = start + itemsPerPage;
    const paginatedServices = allServices.slice(start, end);

    tableBody.innerHTML = '';

    paginatedServices.forEach(service => {
        const subCount = service.SubServices.length;

        if (subCount === 0) {
            const row = document.createElement('tr');
            row.innerHTML = `
                <td>
                    ${service.ServiceName}<br>
                    <button class="btn btn-add btn-sm" onclick="openAddSubserviceModal('${service.ServiceId}')">+ Add Subservice</button>
                </td>
                <td colspan="6" style="text-align:center;">No subservices</td>
            `;
            tableBody.appendChild(row);
            return;
        }

        service.SubServices.forEach((sub, index) => {
            const row = document.createElement('tr');

            if (index === 0) {
                row.innerHTML += `
                    <td rowspan="${subCount}">
                        ${service.ServiceName}<br>
                        <button class="btn btn-add btn-sm" onclick="openAddSubserviceModal('${service.ServiceId}')">+ Add Subservice</button>
                    </td>`;
            }

            row.innerHTML += `
                <td>${sub.SubServiceName}</td>
                <td>₹${sub.Price}</td>
                <td>${sub.DurationMinutes} min</td>
                <td>${sub.Description || ''}</td>
                <td><span class="status ${sub.Status ? 'status-available' : 'status-unavailable'}">${sub.Status ? 'Active' : 'Inactive'}</span></td>
                <td>
                    <div class="action-buttons">
                        <button class="action-btn btn-edit" onclick="editRow('${service.ServiceId}', ${sub.SubServiceId})" title="Edit Service">
                            <i class="fas fa-pencil-alt"></i>
                        </button>
                        <button class="action-btn btn-delete" onclick="deleteSubservice('${service.ServiceId}', ${sub.SubServiceId}, this)" title="Delete Service" ${!sub.Status ? 'disabled' : ''}>
                            <i class="fas fa-trash-alt"></i>
                        </button>
                    </div>
                </td>`;
            tableBody.appendChild(row);
        });
    });

    const totalPages = Math.ceil(allServices.length / itemsPerPage);
    pageInfo.textContent = `Page ${currentPage} of ${totalPages}`;
    prevBtn.disabled = currentPage === 1;
    nextBtn.disabled = currentPage === totalPages;
}

// === Search Filter ===
// === Global Search Across All Pages ===
window.filterServices = function () {
    const input = document.getElementById('search').value.toLowerCase().trim();

    // If no search term, show all services normally with pagination
    if (input === '') {
        renderTablePage(currentPage);
        return;
    }

    // Filter allServices and subservices by matching text
    const filtered = allServices.filter(service => {
        const matchService = service.ServiceName.toLowerCase().includes(input);
        const matchingSubs = service.SubServices.filter(sub =>
            sub.SubServiceName.toLowerCase().includes(input) ||
            (sub.Description && sub.Description.toLowerCase().includes(input)) ||
            sub.Price.toString().includes(input) ||
            (sub.DurationMinutes && sub.DurationMinutes.toString().includes(input))
        );
        return matchService || matchingSubs.length > 0;
    });

    // Render filtered results (no pagination)
    tableBody.innerHTML = '';

    if (filtered.length === 0) {
        tableBody.innerHTML = `<tr><td colspan="7" style="text-align:center;">No matching results found.</td></tr>`;
        pageInfo.textContent = '';
        prevBtn.disabled = nextBtn.disabled = true;
        return;
    }

    filtered.forEach(service => {
        const subCount = service.SubServices.length;

        if (subCount === 0) {
            const row = document.createElement('tr');
            row.innerHTML = `
                <td>${service.ServiceName}</td>
                <td colspan="6" style="text-align:center;">No subservices</td>
            `;
            tableBody.appendChild(row);
            return;
        }

        service.SubServices.forEach((sub, index) => {
            if (
                !service.ServiceName.toLowerCase().includes(input) &&
                !sub.SubServiceName.toLowerCase().includes(input) &&
                !(sub.Description && sub.Description.toLowerCase().includes(input)) &&
                !sub.Price.toString().includes(input) &&
                !(sub.DurationMinutes && sub.DurationMinutes.toString().includes(input))
            ) {
                return; // Skip non-matching subservices
            }

            const row = document.createElement('tr');
            if (index === 0) {
                row.innerHTML += `
                    <td rowspan="${subCount}">
                        ${service.ServiceName}<br>
                        <button class="btn btn-add btn-sm" onclick="openAddSubserviceModal('${service.ServiceId}')">+ Add Subservice</button>
                    </td>`;
            }

            row.innerHTML += `
                <td>${sub.SubServiceName}</td>
                <td>₹${sub.Price}</td>
                <td>${sub.DurationMinutes} min</td>
                <td>${sub.Description || ''}</td>
                <td><span class="status ${sub.Status ? 'status-available' : 'status-unavailable'}">${sub.Status ? 'Active' : 'Inactive'}</span></td>
                <td>
                    <div class="action-buttons">
                        <button class="action-btn btn-edit" onclick="editRow('${service.ServiceId}', ${sub.SubServiceId})" title="Edit Service">
                            <i class="fas fa-pencil-alt"></i>
                        </button>
                        <button class="action-btn btn-delete" onclick="deleteSubservice('${service.ServiceId}', ${sub.SubServiceId}, this)" title="Delete Service" ${!sub.Status ? 'disabled' : ''}>
                            <i class="fas fa-trash-alt"></i>
                        </button>
                    </div>
                </td>`;
            tableBody.appendChild(row);
        });
    });

    // Disable pagination while searching
    pageInfo.textContent = `Search Results: ${filtered.length} services found`;
    prevBtn.disabled = nextBtn.disabled = true;
};


function changePage(direction) {
    currentPage += direction;
    renderTablePage(currentPage);
}

// === Open/Close Modals ===
function openAddSubserviceModal(serviceId) {
    document.getElementById("serviceIdForSubservice").value = serviceId;
    addSubServiceModal.style.display = 'flex';
}

function closeAddSubserviceModal() {
    addSubServiceModal.style.display = 'none';
}

function openAddServiceModal() {
    addServiceModal.style.display = 'flex';
}

function closeAddServiceModal() {
    addServiceModal.style.display = 'none';
    addServiceForm.reset();
}

function closeEditServiceModal() {
    editForm.reset();
    editModal.style.display = 'none';
}

// Delete Subservice
function deleteSubservice(serviceId, subServiceId) {
    if (!confirm('Are you sure you want to delete this subservice?')) return;

    fetch(`${BASE_URL}/${serviceId}/subservices/${subServiceId}`, {  // Using the dynamic BASE_URL
        method: 'DELETE'
    })
        .then(response => {
            if (!response.ok) {
                return response.json().then(error => {
                    throw new Error(error.ExceptionMessage || error.Message || "Unknown error");
                });
            }
            return response.json();
        })
        .then(data => {
            alert(data.Message || 'Subservice deleted successfully.');
            loadServiceData();
        })
        .catch(error => {
            console.error("Error deleting subservice:", error);
            alert("Error deleting subservice: " + error.message);
        });
}

// === Edit Subservice ===
function editRow(serviceId, subServiceId) {
    const service = allServices.find(s => s.ServiceId === serviceId);
    const sub = service?.SubServices.find(x => x.SubServiceId === subServiceId);

    if (!sub) {
        alert("Subservice not found.");
        return;
    }

    editServiceId.value = serviceId;
    editSubServiceId.value = subServiceId;
    editSubName.value = sub.SubServiceName;
    editSubPrice.value = sub.Price;
    editSubDuration.value = sub.DurationMinutes;
    editSubDesc.value = sub.Description;
    editSubStatus.value = sub.Status ? 'Active' : 'Inactive';

    editModal.style.display = 'flex';
}

if (editForm) {
    editForm.addEventListener('submit', function (e) {
        e.preventDefault();

        const payload = {
            SubServiceName: editSubName.value,
            Price: parseFloat(editSubPrice.value),
            DurationMinutes: parseInt(editSubDuration.value),
            Description: editSubDesc.value,
            Status: editSubStatus.value // pass "Active" or "Inactive"
        };

        fetch(`${BASE_URL}/${editServiceId.value}/subservices/${editSubServiceId.value}`, {  // Using the dynamic BASE_URL
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        })
            .then(res => res.json())
            .then(data => {
                if (data.Success) {
                    alert(data.Message || 'Subservice updated successfully.');
                } else {
                    alert(data.Message || 'Error updating subservice.');
                }
                closeEditServiceModal();
                loadServiceData();
            })
            .catch(error => {
                console.error("Error updating subservice:", error);
                alert("Error updating subservice.");
            });
    });
}

// === Add Service and Initial Subservice ===
if (addServiceForm) {
    addServiceForm.addEventListener('submit', async function (e) {
        e.preventDefault();

        const statusValue = document.getElementById('serviceStatus').value;
        const servicePayload = {
            ServiceName: document.getElementById('serviceName').value,
            Description: document.getElementById('serviceDescription').value || '',
            Status: statusValue === 'Active'
        };

        const res = await fetch(BASE_URL, {  // Using the dynamic BASE_URL
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(servicePayload)
        });

        if (!res.ok) {
            alert("Failed to add Service.");
            return;
        }

        const serviceData = await res.json();
        const subPayload = {
            SubServiceName: document.getElementById('subserviceName').value,
            Price: parseFloat(document.getElementById('servicePrice').value),
            DurationMinutes: parseInt(document.getElementById('serviceDuration').value),
            Description: document.getElementById('serviceDescription').value || '',
            Status: statusValue
        };

        const subRes = await fetch(`${BASE_URL}/${serviceData.ServiceId}/subservices`, {  // Using the dynamic BASE_URL
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(subPayload)
        });

        if (!subRes.ok) {
            alert("SubService creation failed. Try again.");
            return;
        }

        alert("Service and SubService added successfully!");
        closeAddServiceModal();
        loadServiceData();
    });
}

// === Add Subservice to Existing Service ===
if (addSubserviceForm) {
    addSubserviceForm.addEventListener('submit', function (e) {
        e.preventDefault();

        const serviceId = document.getElementById("serviceIdForSubservice").value;
        if (!serviceId) {
            alert("Service ID is missing.");
            return;
        }

        const payload = {
            SubServiceName: document.getElementById('subName').value,
            Price: parseFloat(document.getElementById('subservicePrice').value),
            DurationMinutes: parseInt(document.getElementById('subserviceDuration').value),
            Description: document.getElementById('subserviceDescription').value,
            Status: document.getElementById('subserviceStatus').value === 'Active'
        };

        fetch(`${BASE_URL}/${serviceId}/subservices`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        })

            .then(res => res.json())
            .then(data => {
                alert(data.Message || 'Subservice added successfully.');
                closeAddSubserviceModal();
                loadServiceData();
            })
            .catch(err => {
                console.error("Error adding subservice:", err);
                alert("Error adding subservice.");
            });
    });
}