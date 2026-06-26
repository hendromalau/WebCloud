// ==========================================================================
//  Vault Portal JavaScript Controller
// ==========================================================================

document.addEventListener('DOMContentLoaded', () => {
    initNavigation();
    initSettingsForm();
    initPreRegForm();
    loadDashboardStats();
    setDefaultDateTimes();
});

// 1. Navigation Controller (Tab Switching)
function initNavigation() {
    const navLinks = document.querySelectorAll('[data-tab]');
    
    navLinks.forEach(link => {
        link.addEventListener('click', (e) => {
            // Prevent default hash navigation unless needed
            e.preventDefault();
            
            const tabName = link.getAttribute('data-tab');
            if (tabName) {
                switchToTab(tabName);
            }
        });
    });
}

function switchToTab(tabName) {
    // Hide all view sections
    const sections = document.querySelectorAll('.view-section');
    sections.forEach(s => s.classList.remove('active'));
    
    // Deactivate all nav links
    const links = document.querySelectorAll('.nav-link');
    links.forEach(l => l.classList.remove('active'));
    
    // Check if target view exists
    const targetSection = document.getElementById(`${tabName}-view`);
    
    if (targetSection) {
        targetSection.classList.add('active');
        
        // Find corresponding top nav tab to activate
        let parentTab = tabName;
        if (['my-unit', 'tenant-reg', 'vms-desk-settings'].includes(tabName)) {
            parentTab = 'property';
        } else if (['facility-booking', 'announcements', 'feedback'].includes(tabName)) {
            parentTab = 'management';
        } else if (['maintenance-fee', 'water-bill', 'payment-history'].includes(tabName)) {
            parentTab = 'billing';
        } else if (['report-defect', 'defect-history'].includes(tabName)) {
            parentTab = 'defects';
        } else if (['system-settings', 'user-profile'].includes(tabName)) {
            parentTab = 'admin';
        }
        
        const activeLink = document.querySelector(`.nav-link[data-tab="${parentTab}"]`);
        if (activeLink) {
            activeLink.classList.add('active');
        }
    } else {
        // Show Fallback View for pages under construction
        const fallbackSection = document.getElementById('fallback-view');
        const fallbackTitle = document.getElementById('fallback-title');
        const fallbackDesc = document.getElementById('fallback-description');
        
        // Format tab name to Title Case
        const formattedTitle = tabName.split('-').map(word => word.charAt(0).toUpperCase() + word.slice(1)).join(' ');
        
        fallbackTitle.textContent = `${formattedTitle} Page`;
        fallbackDesc.textContent = `This page (${formattedTitle}) is currently simulated. In a production environment, this is connected to the VmsCloud database.`;
        
        fallbackSection.classList.add('active');
    }
}

// 2. Settings Form Submission (VMS Desk Settings Form)
function initSettingsForm() {
    const form = document.getElementById('vms-desk-settings-form');
    const backBtn = document.getElementById('btn-back-settings');
    
    form.addEventListener('submit', (e) => {
        e.preventDefault();
        
        const password = document.getElementById('settings-password').value;
        const confirmPassword = document.getElementById('settings-confirm-password').value;
        const saveBtn = document.getElementById('btn-save-settings');
        
        if (password !== confirmPassword) {
            showToast('Passwords do not match!', 'error');
            return;
        }
        
        // Disable button and show saving feedback
        saveBtn.disabled = true;
        saveBtn.textContent = 'Saving...';
        
        setTimeout(() => {
            saveBtn.disabled = false;
            saveBtn.textContent = 'Save';
            showToast('VMS Desk Settings saved successfully!', 'success');
            
            // Return to dashboard
            setTimeout(() => {
                switchToTab('dashboard');
            }, 1000);
        }, 1200);
    });
    
    backBtn.addEventListener('click', () => {
        switchToTab('dashboard');
    });
}

// 3. Visitor Pre-registration Form
function initPreRegForm() {
    const form = document.getElementById('pre-reg-form');
    
    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        
        const submitBtn = form.querySelector('button[type="submit"]');
        submitBtn.disabled = true;
        submitBtn.textContent = 'Registering...';
        
        const visitorData = {
            visitorName: document.getElementById('reg-visitor-name').value,
            icNo: document.getElementById('reg-ic-no').value,
            cardNo: document.getElementById('reg-card-no').value,
            vehicleNo: document.getElementById('reg-vehicle-no').value,
            purpose: document.getElementById('reg-purpose').value,
            dateFrom: document.getElementById('reg-date-from').value,
            dateTo: document.getElementById('reg-date-to').value,
            hostName: 'John Doe (Apt 12A)'
        };
        
        try {
            const response = await fetch('/api/visitor/register', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(visitorData)
            });
            
            if (response.ok) {
                showToast(`Visitor ${visitorData.visitorName} pre-registered successfully!`, 'success');
                form.reset();
                setDefaultDateTimes();
                loadDashboardStats();
            } else {
                showToast('Failed to register visitor on Cloud.', 'error');
            }
        } catch (error) {
            console.error('Error registering visitor:', error);
            showToast('Network error while registering visitor.', 'error');
        } finally {
            submitBtn.disabled = false;
            submitBtn.textContent = 'Pre-Register Visitor';
        }
    });
}

// 4. Default Date/Time loaders
function setDefaultDateTimes() {
    const now = new Date();
    
    // Set Date From to now
    const fromStr = now.toISOString().slice(0, 16);
    document.getElementById('reg-date-from').value = fromStr;
    
    // Set Date To to end of today (8 hours from now)
    const later = new Date(now.getTime() + (8 * 60 * 60 * 1000));
    const toStr = later.toISOString().slice(0, 16);
    document.getElementById('reg-date-to').value = toStr;
}

// 5. Load stats from mock backend
async function loadDashboardStats() {
    try {
        const response = await fetch('/api/visitor/download');
        if (response.ok) {
            const list = await response.json();
            const statEl = document.getElementById('stat-active-visitors');
            if (statEl && Array.isArray(list)) {
                statEl.textContent = list.length;
            }
        }
    } catch (err) {
        console.warn('Could not connect to WebCloud backend for stats.', err);
    }
}

// 6. Toast alert utility
function showToast(message, type = 'info') {
    const container = document.getElementById('toast-container');
    const toast = document.createElement('div');
    toast.className = `toast toast-${type}`;
    
    // Icon selection
    let icon = '';
    if (type === 'success') {
        icon = `<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2.5"><polyline points="20 6 9 17 4 12"/></svg>`;
    } else if (type === 'error') {
        icon = `<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2.5"><line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/></svg>`;
    }
    
    toast.innerHTML = `${icon} <span>${message}</span>`;
    container.appendChild(toast);
    
    // Slide in
    setTimeout(() => {
        toast.classList.add('show');
    }, 10);
    
    // Remove after delay
    setTimeout(() => {
        toast.classList.remove('show');
        setTimeout(() => {
            toast.remove();
        }, 300);
    }, 3500);
}

// 7. Password visibility toggle
function togglePasswordVisibility(id) {
    const input = document.getElementById(id);
    if (input) {
        if (input.type === 'password') {
            input.type = 'text';
        } else {
            input.type = 'password';
        }
    }
}
