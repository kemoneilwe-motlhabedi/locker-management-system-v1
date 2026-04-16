let currentSection = 'dashboard';
let myStudents = [];

$(document).ready(function () {
    initializeParentDashboard();
    loadParentData();
    setupEventListeners();
});

function initializeParentDashboard() {
    // Set up navigation
    $('.sidebar .nav-link').on('click', function (e) {
        e.preventDefault();

        const section = $(this).data('section');
        if (section) {
            switchSection(section);
        } else if ($(this).attr('id') === 'parentLogoutLink') {
            logout();
        }
    });

    // Quick action buttons
    $('#quickApplyBtn').on('click', () => switchSection('apply-locker'));
    $('#quickPaymentBtn').on('click', () => switchSection('payments'));
    $('#viewStudentsBtn').on('click', () => switchSection('my-students'));
    $('#refreshDashboardBtn').on('click', loadParentData);

    initStudentLinking();
}

function switchSection(section) {
    $('.sidebar .nav-link').removeClass('active');
    $(`.sidebar .nav-link[data-section="${section}"]`).addClass('active');

    $('.content-section').removeClass('active');
    $(`#${section}`).addClass('active');

    currentSection = section;

    if (section === 'apply-locker') {
        loadApplicationData();
    } else if (section === 'my-students') {
        loadStudentsData();
    } else if (section === 'payments') {
        loadPaymentsData();
    } else if (section === 'dashboard') {
        loadParentData();
    }
}

function loadParentData() {
    showLoading();

    $.ajax({
        url: '/Parent/GetMyStudents',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                myStudents = response.students;
                updateDashboardOverview(response.students);
            }
        },
        error: handleApiError
    });

    $.ajax({
        url: '/Parent/GetMyBookings',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updateRecentApplications(response.bookings);
            }
        },
        error: handleApiError,
        complete: hideLoading
    });
}

function updateDashboardOverview(students) {
    $('#studentsCount').text(students.length);

    const applicationsCount = students.filter(s => s.hasPendingApplication).length;
    $('#applicationsCount').text(applicationsCount);

    $.ajax({
        url: '/Parent/GetMyPayments',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                const pendingPayments = response.payments.filter(p => p.status === 'pending').length;
                $('#paymentsCount').text(pendingPayments);
            }
        },
        error: handleApiError
    });
}

function updateRecentApplications(bookings) {
    const container = $('#recentApplications');

    if (!bookings || bookings.length === 0) {
        container.html(`
            <div class="text-center text-muted py-4">
                <i class="bi bi-journal display-4"></i>
                <p class="mt-2">No recent applications</p>
                <button class="btn btn-school mt-2" onclick="switchSection('apply-locker')">
                    Apply for a Locker
                </button>
            </div>
        `);
        return;
    }

    const recentBookings = bookings.slice(0, 5);
    let html = '<div class="list-group list-group-flush">';

    for (let i = 0; i < recentBookings.length; i++) {
        const booking = recentBookings[i];
        html += `
            <div class="list-group-item">
                <div class="d-flex w-100 justify-content-between">
                    <h6 class="mb-1">${booking.studentName}</h6>
                    ${getStatusBadge(booking.status)}
                </div>
                <p class="mb-1">Grade: ${booking.gradeNo}</p>
                <small class="text-muted">
                    Applied: ${formatDate(booking.bookingDate)}
                    ${booking.lockerLocation ? `• Locker: ${booking.lockerLocation}` : ''}
                </small>
            </div>
        `;
    }
    html += '</div>';
    container.html(html);
}

function loadApplicationData() {
    showLoading();

    $.ajax({
        url: '/Parent/GetMyStudents',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updateApplicationForm(response.students);
            }
        },
        error: handleApiError
    });

    $.ajax({
        url: '/Parent/GetMyBookings',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updateApplicationsTable(response.bookings);
            }
        },
        error: handleApiError,
        complete: hideLoading
    });
}

function updateApplicationForm(students) {
    const select = $('#applicationStudent');
    select.empty().append('<option value="">Select a student</option>');

    const eligibleStudents = students.filter(s => !s.hasLocker && !s.hasPendingApplication);

    if (eligibleStudents.length === 0) {
        select.append('<option value="" disabled>No eligible students found</option>');
        return;
    }

    for (let i = 0; i < eligibleStudents.length; i++) {
        const student = eligibleStudents[i];
        select.append(`<option value="${student.studentNo}" data-grade="${student.gradeNo}">
            ${student.name} ${student.surname} (${student.gradeNo})
        </option>`);
    }
}

function updateApplicationsTable(bookings) {
    const tbody = $('#applicationsTable');

    if (!bookings || bookings.length === 0) {
        tbody.html('<tr><td colspan="5" class="text-center text-muted">No applications found</td></tr>');
        return;
    }

    let html = '';
    for (let i = 0; i < bookings.length; i++) {
        const booking = bookings[i];
        html += `
            <tr>
                <td>${booking.studentName}</td>
                <td>${booking.gradeNo}</td>
                <td>${getStatusBadge(booking.status)}</td>
                <td>${booking.lockerLocation || 'Not assigned'}</td>
                <td>${formatDate(booking.bookingDate)}</td>
            </tr>
        `;
    }

    tbody.html(html);
}

function loadStudentsData() {
    showLoading();
    console.log("Loading students data...");

    $.ajax({
        url: '/Parent/GetMyStudents',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updateStudentsTable(response.students);
            } else {
                showToast('Failed to load students', 'error');
            }
        },
        error: function (xhr) {
            console.error('Error loading students:', xhr);
            handleApiError(xhr);
        },
        complete: hideLoading
    });
}

function updateStudentsTable(students) {
    const tbody = $('#studentsTable');

    if (!students || students.length === 0) {
        tbody.html(`
            <tr>
                <td colspan="5" class="text-center text-muted py-4">
                    <i class="bi bi-people display-4 d-block mb-2"></i>
                    No students linked yet.
                    <br>
                    <button class="btn btn-school mt-2" data-bs-toggle="modal" data-bs-target="#linkStudentModal">
                        <i class="bi bi-plus-circle me-2"></i>Add Your First Student
                    </button>
                </td>
            </tr>
        `);
        return;
    }

    let html = '';
    for (let i = 0; i < students.length; i++) {
        const student = students[i];
        const lockerInfo = student.lockerID ? `Locker ${student.lockerID}` : 'No locker assigned';

        // Determine student status based on the API response
        let status = 'No Locker';
        let statusClass = 'warning';

        if (student.hasLocker) {
            status = 'Has Locker';
            statusClass = 'success';
        } else if (student.hasPendingApplication) {
            status = 'Application Pending';
            statusClass = 'info';
        }

        html += `
            <tr>
                <td>${student.studentNo}</td>
                <td>${student.name} ${student.surname}</td>
                <td>${student.gradeNo}</td>
                <td>${lockerInfo}</td>
                <td>${getStatusBadge(status, statusClass)}</td>
            </tr>
        `;
    }

    tbody.html(html);
}

// Helper function to create status badges with different colors
function getStatusBadge(status, type = 'secondary') {
    const typeMap = {
        'success': 'success',
        'warning': 'warning',
        'info': 'info',
        'danger': 'danger',
        'secondary': 'secondary'
    };

    const badgeClass = typeMap[type] || 'secondary';
    return `<span class="badge bg-${badgeClass}">${status}</span>`;
}

function loadPaymentsData() {
    showLoading();

    $.ajax({
        url: '/Parent/GetMyStudents',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updatePaymentForm(response.students);
            }
        },
        error: handleApiError
    });

    $.ajax({
        url: '/Parent/GetMyPayments',
        type: 'GET',
        success: function (response) {
            if (response.success) {
                updatePaymentsTable(response.payments);
            }
        },
        error: handleApiError,
        complete: hideLoading
    });
}

function updatePaymentForm(students) {
    const select = $('#paymentStudent');
    select.empty().append('<option value="">Select a student</option>');

    const eligibleStudents = students.filter(s => s.hasPendingApplication);

    if (eligibleStudents.length === 0) {
        select.append('<option value="" disabled>No students with pending locker assignments</option>');
        return;
    }

    for (let i = 0; i < eligibleStudents.length; i++) {
        const student = eligibleStudents[i];
        select.append(`<option value="${student.studentNo}">
            ${student.name} ${student.surname} (${student.gradeNo})
        </option>`);
    }
}

function updatePaymentsTable(payments) {
    const tbody = $('#paymentsTable');

    if (!payments || payments.length === 0) {
        tbody.html('<tr><td colspan="5" class="text-center text-muted">No payment history found</td></tr>');
        return;
    }

    let html = '';
    for (let i = 0; i < payments.length; i++) {
        const payment = payments[i];
        const proofLink = payment.proofOfPayment
            ? `<a href="/uploads/payments/${payment.proofOfPayment}" target="_blank" class="btn btn-sm btn-outline-primary">View</a>`
            : 'N/A';

        html += `
            <tr>
                <td>${formatDate(payment.paymentDate)}</td>
                <td>${payment.studentName}</td>
                <td>R ${payment.amount.toFixed(2)}</td>
                <td>${getStatusBadge(payment.status)}</td>
                <td>${proofLink}</td>
            </tr>
        `;
    }

    tbody.html(html);
}

// ========== STUDENT LINKING ==========
function initStudentLinking() {
    console.log("Initializing student linking...");

    $('#linkStudentBtn').on('click', function () {
        const studentNo = $('#studentNo').val().trim();
        const studentName = $('#studentName').val().trim();
        const studentSurname = $('#studentSurname').val().trim();
        const studentGrade = $('#studentGrade').val();

        if (!studentNo) return showToast('Please enter student number', 'error');
        if (!studentName) return showToast('Please enter student first name', 'error');
        if (!studentSurname) return showToast('Please enter student surname', 'error');
        if (!studentGrade) return showToast('Please select student grade', 'error');

        const studentData = { studentNo, name: studentName, surname: studentSurname, grade: studentGrade };

        $.ajax({
            url: '/Parent/LinkStudent',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify(studentData),
            success: function (response) {
                if (response.success) {
                    showToast(response.message, 'success');
                    $('#linkStudentModal').modal('hide');
                    $('#studentNo, #studentName, #studentSurname, #studentGrade').val('');
                    loadStudentsData();
                    loadParentData();
                } else {
                    showToast(response.message, 'error');
                }
            },
            error: function (xhr) {
                const response = xhr.responseJSON;
                showToast(response?.message || 'Failed to add student', 'error');
            }
        });
    });

    $('a[data-section="my-students"]').on('click', function () {
        console.log("My Students section clicked");
        loadStudentsData();
    });
}

// ========== EVENT LISTENERS ==========
function setupEventListeners() {
    $('#lockerApplicationForm').on('submit', function (e) {
        e.preventDefault();

        const studentNo = $('#applicationStudent').val();
        const grade = $('#applicationStudent').find('option:selected').data('grade');

        if (!studentNo) {
            showToast('Please select a student', 'error');
            return;
        }

        $.ajax({
            url: '/Parent/ApplyForLocker',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ studentNo, grade }),
            success: function (response) {
                if (response.success) {
                    if (response.onWaitingList) {
                        showToast('Added to waiting list successfully!', 'info');
                    } else if (response.locker) {
                        showToast('Locker provisionally assigned! Please make payment to confirm.', 'success');
                        $('#paymentInstructionsModal').modal('show');
                    } else {
                        showToast('Application submitted successfully!', 'success');
                    }
                    loadApplicationData();
                    loadParentData();
                } else {
                    showToast(response.message, 'error');
                }
            },
            error: handleApiError
        });
    });

    $('#paymentForm').on('submit', function (e) {
        e.preventDefault();

        const studentNo = $('#paymentStudent').val();
        const fileInput = $('#proofOfPayment')[0];

        if (!studentNo) return showToast('Please select a student', 'error');
        if (!fileInput.files.length) return showToast('Please select a proof of payment file', 'error');

        const file = fileInput.files[0];
        const allowedTypes = ['image/jpeg', 'image/jpg', 'image/png', 'application/pdf'];
        const validationError = validateFile(file, allowedTypes, 5);
        if (validationError) return showToast(validationError, 'error');

        const formData = new FormData();
        formData.append('studentNo', studentNo);
        formData.append('proofOfPayment', file);

        showLoading();

        $.ajax({
            url: '/Parent/SubmitPayment',
            type: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            success: function (response) {
                if (response.success) {
                    showToast('Payment submitted successfully! Waiting for admin confirmation.', 'success');
                    $('#paymentForm')[0].reset();
                    loadPaymentsData();
                    loadParentData();
                } else {
                    showToast(response.message, 'error');
                }
            },
            error: handleApiError,
            complete: hideLoading
        });
    });

    $('#quickPaymentBtn').on('click', function () {
        $('#paymentInstructionsModal').modal('show');
    });
}