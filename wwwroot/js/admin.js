// Admin Dashboard JavaScript

let currentSection = 'dashboard';


$(document).ready(function () {
    initializeAdminDashboard();
    loadDashboardData();
    setupEventListeners();
});

function initializeAdminDashboard() {
    // Set up navigation
    $('.sidebar .nav-link').on('click', function (e) {
        e.preventDefault();

        const section = $(this).data('section');
        if (section) {
            switchSection(section);
        } else if ($(this).attr('id') === 'adminLogoutLink') {
            logout();
        }
    });

    // Determine the current page and set the active link on load
    const currentPath = window.location.pathname.toLowerCase();
    let activeSection = 'dashboard'; // Default to dashboard

    if (currentPath.includes('/admin/reports')) {
        activeSection = 'reports';
    } else if (currentPath.includes('/admin/managelockers')) {
        activeSection = 'lockers';
    } else if (currentPath.includes('/admin/managestudents')) {
        activeSection = 'students';
    } else if (currentPath.includes('/admin/waitinglist')) {
        activeSection = 'waiting-list';
    }

    // Set the active class on the correct sidebar link
    $('.sidebar .nav-link').removeClass('active');
    $(`.sidebar .nav-link[data-section="${activeSection}"]`).addClass('active');

    // Quick action buttons
    $('#quickAddLockerBtn').on('click', () => switchSection('lockers'));
    $('#quickViewWaitingListBtn').on('click', () => switchSection('waiting-list'));
    $('#quickManageStudentsBtn').on('click', () => switchSection('students'));
    $('#quickViewReportsBtn').on('click', () => switchSection('reports'));
    $('#refreshDashboardBtn').on('click', loadDashboardData);
}

function switchSection(section) {
    $('.sidebar .nav-link').removeClass('active');
    $(`.sidebar .nav-link[data-section="${section}"]`).addClass('active');

    const sectionRoutes = {
        'dashboard': '/Admin/AdminDashboard',
        'reports': '/Admin/Reports',
        'lockers': '/Admin/ManageLockers',
        'students': '/Admin/ManageStudents',
        'waiting-list': '/Admin/WaitingList'
    };

    const route = sectionRoutes[section];
    route ? window.location.href = route : console.error('Unknown section:', section);
}


function loadDashboardData() {
    showLoading();

    // Load dashboard stats
    $.ajax({
        url: '/Admin/GetDashboardStats',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updateDashboardStats(response.stats);
            }
        },
        error: handleApiError,
        complete: hideLoading
    });

    // Load recent activities
    $.ajax({
        url: '/Admin/GetRecentActivities',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updateRecentActivities(response.activities);
            }
        },
        error: handleApiError
    });

    // Load pending confirmations
    loadPendingConfirmations();
}

function updateDashboardStats(stats) {
    $('#totalLockers').text(stats.totalLockers);
    $('#assignedLockers').text(stats.assignedLockers);
    $('#waitingListCount').text(stats.waitingListCount);
    $('#pendingConfirmations').text(stats.pendingConfirmations);
}

function updateRecentActivities(activities) {
    const container = $('#adminActivityList');

    if (!activities || activities.length === 0) {
        container.html(`
            <div class="list-group-item text-center text-muted py-4">
                <i class="bi bi-activity display-4"></i>
                <p class="mt-2">No recent activities</p>
            </div>
        `);
        return;
    }

    let html = '';
    let i = 0;
    while (i < activities.length) {
        const activity = activities[i];
        const adminName = activity.admin ? activity.admin.name : 'System';
        html += `
            <div class="list-group-item">
                <div class="d-flex w-100 justify-content-between">
                    <h6 class="mb-1">${activity.activity_title}</h6>
                    <small>${formatDate(activity.activity_date)}</small>
                </div>
                <p class="mb-1">${activity.activity_description}</p>
                <small class="text-muted">By: ${adminName}</small>
            </div>
        `;
        i++;
    }

    container.html(html);
}

// ===========================
// PENDING CONFIRMATIONS
// ===========================

function loadPendingConfirmations() {
    $.ajax({
        url: '/Admin/GetPendingConfirmations',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updatePendingConfirmations(response.pending_confirmations);
            }
        },
        error: handleApiError
    });
}

function updatePendingConfirmations(confirmations) {
    const container = $('#pendingConfirmationsList');

    if (!confirmations || confirmations.length === 0) {
        container.html(`
            <div class="text-center text-muted py-3">
                <i class="bi bi-check2-circle display-4"></i>
                <p class="mt-2">No pending confirmations</p>
            </div>`);
        return;
    }

    let html = `
        <div class="table-responsive">
        <table class="table table-sm table-striped">
        <thead><tr><th>Student</th><th>Parent</th><th>Payment Date</th><th>Actions</th></tr></thead><tbody>`;

    let i = 0;
    while (i < confirmations.length) {
        const c = confirmations[i];
        html += `
            <tr>
                <td><strong>${c.student.name} ${c.student.surname}</strong>  
                    <small class="text-muted">${c.student.grade} • ${c.student.studentNo}</small></td>
                <td>${c.student.parentStudents[0]?.parent.name || 'Unknown'}  
                    <small class="text-muted">${c.student.parentStudents[0]?.parent.email || ''}</small></td>
                <td>${formatDate(c.bookingDate)}</td>
                <td>
                    <button class="btn btn-success btn-sm me-1" onclick="confirmAssignment(${c.bookingID})">
                        <i class="bi bi-check-lg"></i> Confirm</button>     
                </td>
            </tr>`;
        i++;
    }

    html += '</tbody></table></div>';
    container.html(html);
}


function loadLockers() {
    showLoading();

    $.ajax({
        url: '/Admin/GetLockers',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updateLockersTable(response.lockers);
            }
        },
        error: handleApiError,
        complete: hideLoading
    });
}

function updateLockersTable(lockers) {
    const tbody = $('#lockersTable tbody');

    if (!lockers || lockers.length === 0) {
        tbody.html('<tr><td colspan="5" class="text-center text-muted">No lockers found</td></tr>');
        return;
    }

    let html = '';
    for (const locker of lockers) {
        const assignedTo = locker.students && locker.students.length > 0
            ? locker.students.map(s => `${s.name} ${s.surname}`).join(', ')
            : 'Not Assigned';

        html += `
            <tr>
                <td>${locker.lockerID}</td>
                <td>${locker.location}</td>
                <td>${locker.size}</td>
                <td>${getStatusBadge(locker.status)}</td>
                <td>${assignedTo}</td>
            </tr>
        `;
    }

    tbody.html(html);

    // Initialize DataTable if not already initialized
    if (!$.fn.DataTable.isDataTable('#lockersTable')) {
        $('#lockersTable').DataTable({
            pageLength: 10,
            responsive: true
        });
    }
}

function loadWaitingList() {
    showLoading();

    $.ajax({
        url: '/Admin/GetWaitingList',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updateWaitingListTable(response.waiting_list);
            }
        },
        error: handleApiError,
        complete: hideLoading
    });
}

function updateWaitingListTable(waitingList) {
    const tbody = $('#waitingListTable tbody');

    if (!waitingList || waitingList.length === 0) {
        tbody.html('<tr><td colspan="4" class="text-center text-muted">No students on waiting list</td></tr>');
        return;
    }

    let html = '';
    for (const booking of waitingList) {
        const daysWaiting = Math.floor((new Date() - new Date(booking.bookingDate)) / (1000 * 60 * 60 * 24));

        html += `
            <tr>
                <td>${booking.student.name} ${booking.student.surname}</td>
                <td>${booking.student.gradeNo}</td>
                <td>${formatDate(booking.bookingDate)}</td>
                <td>
                    <span class="badge bg-secondary">${daysWaiting} days</span>
                </td>
            </tr>
        `;
    }

    tbody.html(html);

    if (!$.fn.DataTable.isDataTable('#waitingListTable')) {
        $('#waitingListTable').DataTable({
            pageLength: 10,
            responsive: true
        });
    }
}

function loadStudents() {
    showLoading();

    $.ajax({
        url: '/Admin/GetStudents',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updateStudentsTable(response.students);
            }
        },
        error: handleApiError,
        complete: hideLoading
    });
}

function updateStudentsTable(students) {
    const tbody = $('#studentsTable tbody');

    if (!students || students.length === 0) {
        tbody.html('<tr><td colspan="6" class="text-center text-muted">No students found</td></tr>');
        return;
    }

    let html = '';
    for (let i = 0; i < students.length; i++) {
        const student = students[i];
        const parent = student.parentStudents && student.parentStudents.length > 0
            ? student.parentStudents[0].parent
            : null;
        const parentName = parent ? `${parent.name} ${parent.surname}` : 'Not linked';
        const lockerInfo = student.locker ? `Locker ${student.locker.lockerID} - ${student.locker.location}` : 'No locker';

        html += `
            <tr>
                <td>${student.studentNo}</td>
                <td>${student.name} ${student.surname}</td>
                <td>${student.gradeNo}</td>
                <td>${lockerInfo}</td>
                <td>${parentName}</td>
                <td>${student.locker ? getStatusBadge('Assigned') : getStatusBadge('Unassigned')}</td>
            </tr>
        `;
    }

    tbody.html(html);

    if (!$.fn.DataTable.isDataTable('#studentsTable')) {
        $('#studentsTable').DataTable({
            pageLength: 10,
            responsive: true
        });
    }
}

/*function loadReports() {
    // The loadAllReports function is defined in Reports.cshtml and is expected to be in the global scope.
    // We use a slight delay to ensure the DOM is fully loaded and the Reports.cshtml script has executed.
    setTimeout(function () {
        if (typeof loadAllReports === 'function') {
            loadAllReports();
        } else {
            console.error('loadAllReports function not found. Reports.cshtml script may not be loaded.');
        }
    }, 100); // 100ms delay to allow the view script to execute
}*/



function setupEventListeners() {
    // Add locker functionality
    $('#addLockerBtn').on('click', function () {
        $('#addLockerModal').modal('show');
    });

    $('#saveLockerBtn').on('click', function () {
        const location = $('#lockerLocation').val();
        const size = $('#lockerSize').val();
        const status = $('#lockerStatus').val();

        if (!location || !size || !status) {
            showToast('Please fill in all fields', 'error');
            return;
        }

        $.ajax({
            url: '/Admin/AddLocker',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ location, size, status }),
            success: function (response) {
                if (response.success) {
                    showToast('Locker added successfully!', 'success');
                    $('#addLockerModal').modal('hide');
                    $('#addLockerForm')[0].reset();
                    loadLockers();
                } else {
                    showToast(response.message, 'error');
                }
            },
            error: handleApiError
        });
    });
}

function confirmAssignment(bookingId) {
    if (!confirm('Are you sure you want to confirm this locker assignment?')) {
        return;
    }

    $.ajax({
        url: '/Admin/ConfirmAssignment',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify({ bookingId }),
        success: function (response) {
            if (response.success) {
                showToast('Locker assignment confirmed successfully!', 'success');
                loadDashboardData();
                loadPendingConfirmations();
            } else {
                showToast(response.message, 'error');
            }
        },
        error: handleApiError
    });
}

function viewPaymentDetails(paymentID) {
    if (!paymentID || paymentID === 'null') {
        showToast('Payment ID is missing or invalid for this booking.', 'error');
        return;
    }

    // Ensure paymentID is an integer for the AJAX call
    const id = parseInt(paymentID);
    if (isNaN(id)) {
        showToast('Invalid Payment ID format.', 'error');
        return;
    }

    $.ajax({
        url: '/Admin/GetPaymentDetails',
        type: 'GET',
        data: { paymentID: id },
        success: function (response) {
            if (!response.success || !response.payment) {
                showToast('Failed to retrieve payment details.', 'error');
                return;
            }

            const payment = response.payment;

            $('#paymentDetailsModal .modal-body').html(`
                <div class="mb-2"><strong>Amount:</strong> R${payment.amount.toFixed(2)}</div>
                <div class="mb-2"><strong>Status:</strong> ${payment.status}</div>
                <div class="mb-2"><strong>Payment Date:</strong> ${formatDate(payment.paymentDate)}</div>
                <div class="mb-2"><strong>Parent:</strong> ${payment.parent.name} ${payment.parent.surname}</div>
                <div class="mb-2"><strong>Email:</strong> ${payment.parent.email}</div>
                <div class="mb-3">
                    <strong>Proof of Payment:</strong>
                    ${payment.proofOfPayment ?
                    `<a href="/uploads/payments/${payment.proofOfPayment}" target="_blank" class="btn btn-sm btn-primary ms-2">View Proof</a>` :
                    `<span class="text-danger ms-2">No Proof Uploaded</span>`}
                </div>
            `);

            $('#paymentDetailsModal').modal('show');
        },
        error: function (xhr) {
            handleApiError(xhr);
        }
    });
}
