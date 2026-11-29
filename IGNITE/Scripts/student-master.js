/**
 * IGNITE — Student Master Page Interactive Scripts
 * Handles user profile dropdown, responsive mobile drawer toggle, and UI micro-interactions.
 */

document.addEventListener('DOMContentLoaded', function () {
    initUserProfileDropdown();
    initMobileNav();
    initNotificationBell();
    initStudentGlobalSearch();
});

function initNotificationBell() {
    const btn = document.getElementById('btnNotifToggle');
    const menu = document.getElementById('notifDropdownMenu');
    if (!btn || !menu) return;

    btn.addEventListener('click', function (e) {
        e.stopPropagation();
        menu.style.display = (menu.style.display === 'block') ? 'none' : 'block';
    });

    document.addEventListener('click', function (e) {
        if (!menu.contains(e.target) && !btn.contains(e.target)) {
            menu.style.display = 'none';
        }
    });
}

function initStudentGlobalSearch() {
    const input = document.getElementById('studentGlobalSearchInput');
    if (!input) return;

    const params = new URLSearchParams(window.location.search);
    if (params.get('q')) {
        input.value = params.get('q');
    }

    input.addEventListener('keydown', function (e) {
        if (e.key === 'Enter') {
            e.preventDefault();
            const q = input.value.trim();
            if (!q) return;
            const path = window.location.pathname;
            const studentRoot = path.substring(0, path.lastIndexOf('/') + 1);
            window.location.href = studentRoot + 'Tasks.aspx?q=' + encodeURIComponent(q);
        }
    });
}

/**
 * Initializes the student user profile dropdown menu.
 */
function initUserProfileDropdown() {
    const trigger = document.getElementById('userProfileTrigger');
    const dropdown = document.getElementById('userDropdownMenu');

    if (!trigger || !dropdown) return;

    trigger.addEventListener('click', function (e) {
        e.stopPropagation();
        const isOpen = dropdown.classList.contains('show');
        if (isOpen) {
            dropdown.classList.remove('show');
            trigger.classList.remove('active');
        } else {
            dropdown.classList.add('show');
            trigger.classList.add('active');
        }
    });

    // Close when clicking outside
    document.addEventListener('click', function (e) {
        if (!dropdown.contains(e.target) && !trigger.contains(e.target)) {
            dropdown.classList.remove('show');
            trigger.classList.remove('active');
        }
    });

    // Close on Escape key press
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && dropdown.classList.contains('show')) {
            dropdown.classList.remove('show');
            trigger.classList.remove('active');
            trigger.focus();
        }
    });
}

/**
 * Initializes mobile responsive navigation drawer.
 */
function initMobileNav() {
    const toggleBtn = document.getElementById('mobileNavToggle');
    const mainNav = document.getElementById('mainNav');

    if (!toggleBtn || !mainNav) return;

    toggleBtn.addEventListener('click', function (e) {
        e.stopPropagation();
        mainNav.classList.toggle('mobile-open');
    });

    // Close mobile nav when clicking any nav link
    const navLinks = mainNav.querySelectorAll('.nav-item-link');
    navLinks.forEach(function (link) {
        link.addEventListener('click', function () {
            mainNav.classList.remove('mobile-open');
        });
    });

    // Close on outside click on mobile
    document.addEventListener('click', function (e) {
        if (mainNav.classList.contains('mobile-open') && !mainNav.contains(e.target) && !toggleBtn.contains(e.target)) {
            mainNav.classList.remove('mobile-open');
        }
    });
}
