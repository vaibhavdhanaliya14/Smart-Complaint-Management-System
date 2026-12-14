const API_BASE = '/api';

// State
let currentUser = JSON.parse(localStorage.getItem('user')) || null;
let currentToken = localStorage.getItem('token') || null;
let allComplaints = [];

// DOM Elements
const authSection = document.getElementById('authSection');
const dashboardSection = document.getElementById('dashboardSection');
const userHeaderSection = document.getElementById('userHeaderSection');
const userNameDisplay = document.getElementById('userNameDisplay');
const userRoleBadge = document.getElementById('userRoleBadge');
const complaintsContainer = document.getElementById('complaintsContainer');
const newComplaintModal = document.getElementById('newComplaintModal');
const filterStatus = document.getElementById('filterStatus');

// Init
document.addEventListener('DOMContentLoaded', () => {
  if (currentToken && currentUser) {
    showDashboard();
  } else {
    showAuth();
  }
});

// Auth Tabs
function switchAuthTab(mode) {
  const loginTab = document.getElementById('tabLogin');
  const registerTab = document.getElementById('tabRegister');
  const loginForm = document.getElementById('loginForm');
  const registerForm = document.getElementById('registerForm');

  if (mode === 'login') {
    loginTab.classList.add('active');
    registerTab.classList.remove('active');
    loginForm.classList.remove('hidden');
    registerForm.classList.add('hidden');
  } else {
    loginTab.classList.remove('active');
    registerTab.classList.add('active');
    loginForm.classList.add('hidden');
    registerForm.classList.remove('hidden');
  }
}

// Login
async function handleLogin(e) {
  e.preventDefault();
  const email = document.getElementById('loginEmail').value.trim();
  const password = document.getElementById('loginPassword').value;

  try {
    const res = await fetch(`${API_BASE}/auth/login`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password })
    });

    const data = await res.json();
    if (!res.ok) {
      throw new Error(data.message || 'Login failed');
    }

    setSession(data);
    showToast('Login successful!', 'success');
    showDashboard();
  } catch (err) {
    showToast(err.message, 'error');
  }
}

// Register
async function handleRegister(e) {
  e.preventDefault();
  const name = document.getElementById('regName').value.trim();
  const email = document.getElementById('regEmail').value.trim();
  const password = document.getElementById('regPassword').value;

  try {
    const res = await fetch(`${API_BASE}/auth/register`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ name, email, password })
    });

    const data = await res.json();
    if (!res.ok) {
      throw new Error(data.message || 'Registration failed');
    }

    setSession(data);
    showToast('Account created successfully!', 'success');
    showDashboard();
  } catch (err) {
    showToast(err.message, 'error');
  }
}

function setSession(authData) {
  currentToken = authData.token;
  currentUser = {
    id: authData.userId,
    name: authData.name,
    email: authData.email,
    role: authData.role
  };
  localStorage.setItem('token', currentToken);
  localStorage.setItem('user', JSON.stringify(currentUser));
}

function handleLogout() {
  localStorage.removeItem('token');
  localStorage.removeItem('user');
  currentToken = null;
  currentUser = null;
  allComplaints = [];
  showAuth();
  showToast('Logged out.', 'success');
}

function showAuth() {
  authSection.classList.remove('hidden');
  dashboardSection.classList.add('hidden');
  userHeaderSection.classList.add('hidden');
}

function showDashboard() {
  authSection.classList.add('hidden');
  dashboardSection.classList.remove('hidden');
  userHeaderSection.classList.remove('hidden');

  userNameDisplay.textContent = currentUser.name;
  userRoleBadge.textContent = currentUser.role;
  userRoleBadge.className = `role-tag ${currentUser.role === 'Admin' ? 'admin' : ''}`;

  fetchComplaints();
}

// Fetch Complaints
async function fetchComplaints() {
  try {
    const res = await fetch(`${API_BASE}/complaint`, {
      headers: {
        'Authorization': `Bearer ${currentToken}`
      }
    });

    if (res.status === 401) {
      handleLogout();
      return;
    }

    if (!res.ok) throw new Error('Failed to load complaints');

    allComplaints = await res.json();
    updateStats();
    renderComplaints();
  } catch (err) {
    showToast(err.message, 'error');
  }
}

// Render Stats
function updateStats() {
  document.getElementById('statTotal').textContent = allComplaints.length;
  document.getElementById('statPending').textContent = allComplaints.filter(c => c.status === 'Pending').length;
  document.getElementById('statInProgress').textContent = allComplaints.filter(c => c.status === 'InProgress').length;
  document.getElementById('statResolved').textContent = allComplaints.filter(c => c.status === 'Resolved').length;
}

// Render Complaints List
function renderComplaints() {
  const filter = filterStatus.value;
  const filtered = filter === 'All' 
    ? allComplaints 
    : allComplaints.filter(c => c.status === filter);

  if (filtered.length === 0) {
    complaintsContainer.innerHTML = `
      <div class="empty-state">
        <h3>No complaints found</h3>
        <p>No complaints match the current filter.</p>
      </div>
    `;
    return;
  }

  complaintsContainer.innerHTML = filtered.map(c => {
    const dateFormatted = new Date(c.createdAt).toLocaleDateString(undefined, {
      month: 'short', day: 'numeric', year: 'numeric', hour: '2-digit', minute: '2-digit'
    });

    const isAdmin = currentUser.role === 'Admin';
    const canDelete = isAdmin || c.userId === currentUser.id;

    const statusOptions = ['Pending', 'InProgress', 'Resolved', 'Rejected']
      .map(s => `<option value="${s}" ${c.status === s ? 'selected' : ''}>${s}</option>`)
      .join('');

    return `
      <div class="complaint-card">
        <div class="card-header">
          <div>
            <h3 class="complaint-title">#${c.id} - ${escapeHtml(c.title)}</h3>
            ${isAdmin && c.userName ? `<small style="color: #818cf8;">By: ${escapeHtml(c.userName)} (${escapeHtml(c.userEmail || '')})</small>` : ''}
          </div>
          <span class="badge badge-${c.status}">
            ● ${c.status}
          </span>
        </div>
        <p class="complaint-desc">${escapeHtml(c.description)}</p>
        <div class="card-footer">
          <div>
            <span>Filed: ${dateFormatted}</span>
            ${c.updatedAt ? `<span style="margin-left: 1rem;">Updated: ${new Date(c.updatedAt).toLocaleDateString()}</span>` : ''}
          </div>
          <div style="display: flex; gap: 0.5rem; align-items: center;">
            ${isAdmin ? `
              <select class="form-control" style="width: auto; padding: 0.35rem 0.6rem; font-size: 0.85rem;" onchange="updateComplaintStatus(${c.id}, this.value)">
                ${statusOptions}
              </select>
            ` : ''}
            ${canDelete ? `
              <button class="btn btn-danger" onclick="deleteComplaint(${c.id})">Delete</button>
            ` : ''}
          </div>
        </div>
      </div>
    `;
  }).join('');
}

// Create Complaint
async function handleCreateComplaint(e) {
  e.preventDefault();
  const title = document.getElementById('newTitle').value.trim();
  const description = document.getElementById('newDescription').value.trim();

  try {
    const res = await fetch(`${API_BASE}/complaint`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${currentToken}`
      },
      body: JSON.stringify({ title, description })
    });

    const data = await res.json();
    if (!res.ok) throw new Error(data.message || 'Failed to submit complaint');

    closeNewModal();
    document.getElementById('newComplaintForm').reset();
    showToast('Complaint submitted successfully!', 'success');
    fetchComplaints();
  } catch (err) {
    showToast(err.message, 'error');
  }
}

// Update Status (Admin)
async function updateComplaintStatus(id, newStatus) {
  try {
    const res = await fetch(`${API_BASE}/complaint/${id}/status`, {
      method: 'PATCH',
      headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${currentToken}`
      },
      body: JSON.stringify({ status: newStatus })
    });

    const data = await res.json();
    if (!res.ok) throw new Error(data.message || 'Failed to update status');

    showToast(`Status updated to ${newStatus}`, 'success');
    fetchComplaints();
  } catch (err) {
    showToast(err.message, 'error');
  }
}

// Delete Complaint
async function deleteComplaint(id) {
  if (!confirm(`Are you sure you want to delete complaint #${id}?`)) return;

  try {
    const res = await fetch(`${API_BASE}/complaint/${id}`, {
      method: 'DELETE',
      headers: {
        'Authorization': `Bearer ${currentToken}`
      }
    });

    if (!res.ok) throw new Error('Failed to delete complaint');

    showToast('Complaint deleted.', 'success');
    fetchComplaints();
  } catch (err) {
    showToast(err.message, 'error');
  }
}

// Modal Controls
function openNewModal() {
  newComplaintModal.classList.remove('hidden');
}

function closeNewModal() {
  newComplaintModal.classList.add('hidden');
}

// Toast
function showToast(msg, type = 'success') {
  const existing = document.querySelector('.toast');
  if (existing) existing.remove();

  const toast = document.createElement('div');
  toast.className = `toast ${type}`;
  toast.textContent = msg;
  document.body.appendChild(toast);

  setTimeout(() => {
    toast.remove();
  }, 3500);
}

function escapeHtml(str) {
  if (!str) return '';
  return str.replace(/[&<>'"]/g, 
    tag => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', "'": '&#39;', '"': '&quot;' }[tag] || tag)
  );
}

