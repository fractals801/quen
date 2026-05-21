// login.js - Vanilla ES6 JavaScript

const API_BASE = '/api';

class AuthManager {
    constructor() {
        this.init();
    }

    init() {
        const loginForm = document.getElementById('loginForm');
        if (loginForm) {
            loginForm.addEventListener('submit', (e) => this.handleLogin(e));
        }
    }

    async handleLogin(event) {
        event.preventDefault();
        
        const username = document.getElementById('username').value;
        const password = document.getElementById('password').value;
        const errorMessage = document.getElementById('errorMessage');

        try {
            const response = await fetch(`${API_BASE}/auth/login`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({ username, password })
            });

            const data = await response.json();

            if (response.ok) {
                localStorage.setItem('user', JSON.stringify(data.user));
                window.location.href = '/dashboard.html';
            } else {
                this.showError(errorMessage, data.message || 'Error al iniciar sesión');
            }
        } catch (error) {
            this.showError(errorMessage, 'Error de conexión. Intente nuevamente.');
            console.error('Login error:', error);
        }
    }

    showError(element, message) {
        element.textContent = message;
        element.style.display = 'block';
    }
}

// Check if already logged in
async function checkAuth() {
    try {
        const response = await fetch(`${API_BASE}/auth/current`);
        if (response.ok) {
            const data = await response.json();
            if (data.authenticated) {
                window.location.href = '/dashboard.html';
            }
        }
    } catch (error) {
        console.log('Not authenticated');
    }
}

// Initialize
document.addEventListener('DOMContentLoaded', () => {
    new AuthManager();
    // checkAuth(); // Descomentar si se quiere redirigir automáticamente
});
