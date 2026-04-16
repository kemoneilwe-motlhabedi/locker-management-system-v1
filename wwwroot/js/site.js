// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
// Global utility functions and common functionality

// Toast notification system
function showToast(message, type = 'info', duration = 5000) {
    // Remove any existing toasts
    $('.toast').remove();

    let icon, bgColor;
    switch (type) {
        case 'success':
            icon = 'bi-check-circle';
            bgColor = 'bg-success';
            break;
        case 'error':
            icon = 'bi-exclamation-circle';
            bgColor = 'bg-danger';
            break;
        case 'warning':
            icon = 'bi-exclamation-triangle';
            bgColor = 'bg-warning';
            break;
        case 'info':
        default:
            icon = 'bi-info-circle';
            bgColor = 'bg-info';
    }

    const toast = $(`
        <div class="toast align-items-center text-white ${bgColor} border-0" role="alert" data-bs-delay="${duration}">
            <div class="d-flex">
                <div class="toast-body">
                    <i class="bi ${icon} me-2"></i>
                    ${message}
                </div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
            </div>
        </div>
    `);

    $('#toastContainer').append(toast);
    const bsToast = new bootstrap.Toast(toast[0]);
    bsToast.show();

    // Auto remove after duration
    setTimeout(() => {
        toast.remove();
    }, duration + 1000);
}

// Loading spinner functions
function showLoading() {
    $('#loadingSpinner').show();
    $('body').addClass('content-loading');
}

function hideLoading() {
    $('#loadingSpinner').hide();
    $('body').removeClass('content-loading');
}

// Form validation helper
function validateForm(formId) {
    const form = document.getElementById(formId);
    if (!form.checkValidity()) {
        form.classList.add('was-validated');
        return false;
    }
    return true;
}

// API error handler
function handleApiError(xhr, defaultMessage = 'An error occurred. Please try again.') {
    const response = xhr.responseJSON;
    const message = response?.message || defaultMessage;
    showToast(message, 'error');
    console.error('API Error:', xhr.status, message);
}

// Session management
function checkSession() {
    return $.ajax({
        url: '/api/auth/check-session',
        type: 'GET'
    });
}

function logout() {
    $.ajax({
        url: '/api/auth/logout',
        type: 'POST',
        success: function () {
            window.location.href = '/Home/Index';
        },
        error: function () {
            window.location.href = '/Home/Index';
        }
    });
}

// Date formatting
function formatDate(dateString) {
    const date = new Date(dateString);
    return date.toLocaleDateString('en-ZA', {
        year: 'numeric',
        month: 'short',
        day: 'numeric',
        hour: '2-digit',
        minute: '2-digit'
    });
}

// Status badge generator
function getStatusBadge(status) {
    const statusConfig = {
        'confirmed': { class: 'bg-success', text: 'Confirmed' },
        'pending_confirmation': { class: 'bg-warning', text: 'Pending Confirmation' },
        'provisional': { class: 'bg-info', text: 'Provisional' },
        'waiting': { class: 'bg-secondary', text: 'Waiting List' },
        'rejected': { class: 'bg-danger', text: 'Rejected' },
        'pending': { class: 'bg-warning', text: 'Pending' },
        'Assigned': { class: 'bg-success', text: 'Assigned' },
        'Available': { class: 'bg-info', text: 'Available' },
        'Maintenance': { class: 'bg-danger', text: 'Maintenance' },
        'reserved': { class: 'bg-warning', text: 'Reserved' }
    };

    const config = statusConfig[status] || { class: 'bg-secondary', text: status };
    return `<span class="badge ${config.class} status-badge">${config.text}</span>`;
}


// File validation
function validateFile(file, allowedTypes, maxSizeMB = 5) {
    if (!file) return 'No file selected';

    if (!allowedTypes.includes(file.type)) {
        return 'Invalid file type. Please select a valid file.';
    }

    if (file.size > maxSizeMB * 1024 * 1024) {
        return `File size must be less than ${maxSizeMB}MB.`;
    }

    return null;
}

// Initialize tooltips
$(document).ready(() => {
    const tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    const tooltipList = tooltipTriggerList.map(tooltipTriggerEl => new bootstrap.Tooltip(tooltipTriggerEl));

    $(document).ajaxError((event, xhr) => {
        switch (xhr.status) {
            case 401:
                showToast('Your session has expired. Please login again.', 'error');
                setTimeout(() => window.location.href = '/Home/Login', 2000);
                break;
            case 403:
                showToast('Access denied. Please contact administrator.', 'error');
                break;
        }
    });

    if ($('#sessionTime').length) {
        $('#sessionTime').text(new Date().toLocaleTimeString('en-ZA'));
    }
});