// app.js - Vanilla ES6 JavaScript para el Dashboard

const API_BASE = '/api';

class Auth {
    constructor() {
        this.user = JSON.parse(localStorage.getItem('user') || 'null');
    }

    isAuthenticated() {
        return this.user !== null;
    }

    getUser() {
        return this.user;
    }

    getRole() {
        return this.user?.role || '';
    }

    hasRole(roles) {
        if (!this.user) return false;
        const userRoles = Array.isArray(roles) ? roles : [roles];
        return userRoles.includes(this.user.role);
    }

    async logout() {
        try {
            await fetch(`${API_BASE}/auth/logout`, { method: 'POST' });
        } catch (error) {
            console.error('Logout error:', error);
        }
        localStorage.removeItem('user');
        window.location.href = '/login.html';
    }
}

class App {
    constructor() {
        this.auth = new Auth();
        this.plugins = [];
        this.users = [];
        this.currentPluginId = null;
        this.executeModal = null;
        
        this.init();
    }

    init() {
        if (!this.auth.isAuthenticated()) {
            window.location.href = '/login.html';
            return;
        }

        this.executeModal = new bootstrap.Modal(document.getElementById('executeModal'));
        this.setupEventListeners();
        this.loadUserInfo();
        this.checkPermissions();
        this.loadDashboard();
    }

    setupEventListeners() {
        // Navigation
        document.querySelectorAll('.nav-link[data-page]').forEach(link => {
            link.addEventListener('click', (e) => {
                e.preventDefault();
                const page = link.dataset.page;
                this.navigate(page);
            });
        });

        // Create plugin form
        const form = document.getElementById('createPluginForm');
        if (form) {
            form.addEventListener('submit', (e) => this.handleCreatePlugin(e));
        }
    }

    loadUserInfo() {
        const user = this.auth.getUser();
        if (user) {
            document.getElementById('userName').textContent = user.username;
            document.getElementById('userRole').textContent = user.role;
        }
    }

    checkPermissions() {
        const isAdminOrDeveloper = this.auth.hasRole(['Admin', 'Developer']);
        const isAdmin = this.auth.hasRole('Admin');

        // Ocultar/mostrar elementos según permisos
        const navUsers = document.getElementById('navUsers');
        const navCreatePlugin = document.getElementById('navCreatePlugin');
        const btnNewPlugin = document.getElementById('btnNewPlugin');

        if (navUsers) navUsers.style.display = isAdmin ? 'block' : 'none';
        if (navCreatePlugin) navCreatePlugin.style.display = isAdminOrDeveloper ? 'block' : 'none';
        if (btnNewPlugin) btnNewPlugin.style.display = isAdminOrDeveloper ? 'inline-block' : 'none';
    }

    navigate(page) {
        // Update active nav link
        document.querySelectorAll('.nav-link').forEach(link => {
            link.classList.toggle('active', link.dataset.page === page);
        });

        // Show corresponding view
        document.querySelectorAll('.view-section').forEach(section => {
            section.classList.add('d-none');
        });
        document.getElementById(`view-${page}`)?.classList.remove('d-none');

        // Load data based on page
        switch(page) {
            case 'dashboard':
                this.loadDashboard();
                break;
            case 'plugins':
                this.loadPlugins();
                break;
            case 'users':
                this.loadUsers();
                break;
            case 'create-plugin':
                this.resetCreateForm();
                break;
        }

        // Close mobile sidebar
        document.getElementById('sidebar')?.classList.remove('show');
    }

    async loadDashboard() {
        try {
            const [pluginsRes, usersRes] = await Promise.all([
                fetch(`${API_BASE}/plugins`, { headers: this.getAuthHeaders() }),
                fetch(`${API_BASE}/plugins`, { headers: this.getAuthHeaders() }) // Usamos plugins como ejemplo
            ]);

            if (pluginsRes.ok) {
                this.plugins = await pluginsRes.json();
                const activePlugins = this.plugins.filter(p => p.isActive).length;
                
                document.getElementById('totalPlugins').textContent = this.plugins.length;
                document.getElementById('activePlugins').textContent = activePlugins;
            }

            // Recent plugins
            const recentPluginsEl = document.getElementById('recentPlugins');
            if (this.plugins.length > 0) {
                recentPluginsEl.innerHTML = this.plugins.slice(0, 5).map(plugin => `
                    <div class="list-group-item d-flex justify-content-between align-items-center">
                        <div>
                            <strong>${this.escapeHtml(plugin.name)}</strong>
                            <br>
                            <small class="text-muted">${this.escapeHtml(plugin.description || 'Sin descripción')}</small>
                        </div>
                        <span class="status-badge ${plugin.isActive ? 'status-active' : 'status-inactive'}">
                            ${plugin.isActive ? 'Activo' : 'Inactivo'}
                        </span>
                    </div>
                `).join('');
            } else {
                recentPluginsEl.innerHTML = '<div class="text-center py-3 text-muted">No hay plugins registrados</div>';
            }
        } catch (error) {
            console.error('Error loading dashboard:', error);
        }
    }

    async loadPlugins() {
        try {
            const response = await fetch(`${API_BASE}/plugins`, { headers: this.getAuthHeaders() });
            
            if (!response.ok) {
                throw new Error('Error al cargar plugins');
            }

            this.plugins = await response.json();
            const container = document.getElementById('pluginsList');

            if (this.plugins.length === 0) {
                container.innerHTML = '<div class="text-center py-5 text-muted">No hay plugins registrados</div>';
                return;
            }

            container.innerHTML = this.plugins.map(plugin => `
                <div class="col-md-6 col-lg-4">
                    <div class="card plugin-card h-100">
                        <div class="card-body">
                            <div class="d-flex justify-content-between align-items-start mb-2">
                                <h5 class="card-title mb-0">${this.escapeHtml(plugin.name)}</h5>
                                <span class="status-badge ${plugin.isActive ? 'status-active' : 'status-inactive'}">
                                    ${plugin.isActive ? '✓' : '✗'}
                                </span>
                            </div>
                            <p class="card-text text-muted small">${this.escapeHtml(plugin.description || 'Sin descripción')}</p>
                            <small class="text-muted d-block mb-3">
                                Creado por: ${plugin.createdBy || 'Desconocido'}
                            </small>
                            <div class="d-flex gap-2 flex-wrap">
                                <button class="btn btn-sm btn-outline-primary" onclick="app.executePluginModal(${plugin.id})">
                                    <i class="bi bi-play"></i> Ejecutar
                                </button>
                                ${this.auth.hasRole(['Admin', 'Developer']) ? `
                                <button class="btn btn-sm btn-outline-secondary" onclick="app.togglePluginStatus(${plugin.id}, ${!plugin.isActive})">
                                    <i class="bi bi-${plugin.isActive ? 'pause' : 'play'}"></i> ${plugin.isActive ? 'Desactivar' : 'Activar'}
                                </button>
                                ` : ''}
                                ${this.auth.hasRole('Admin') ? `
                                <button class="btn btn-sm btn-outline-danger" onclick="app.deletePlugin(${plugin.id})">
                                    <i class="bi bi-trash"></i> Eliminar
                                </button>
                                ` : ''}
                            </div>
                        </div>
                    </div>
                </div>
            `).join('');
        } catch (error) {
            console.error('Error loading plugins:', error);
            document.getElementById('pluginsList').innerHTML = 
                '<div class="text-center py-5 text-danger">Error al cargar plugins</div>';
        }
    }

    async loadUsers() {
        // Nota: Se necesitaría implementar un endpoint de usuarios
        document.getElementById('usersList').innerHTML = 
            '<div class="text-center py-5 text-muted">Funcionalidad en desarrollo</div>';
    }

    showCreatePluginModal() {
        this.navigate('create-plugin');
    }

    resetCreateForm() {
        document.getElementById('createPluginForm')?.reset();
    }

    async validatePlugin() {
        const code = document.getElementById('pluginCode').value;
        
        try {
            const response = await fetch(`${API_BASE}/plugins/validate`, {
                method: 'POST',
                headers: { ...this.getAuthHeaders(), 'Content-Type': 'application/json' },
                body: JSON.stringify({ code })
            });

            const result = await response.json();
            
            if (result.valid) {
                alert('✓ El código es válido');
            } else {
                alert('✗ Errores en el código:\n' + result.errors.join('\n'));
            }
        } catch (error) {
            // Validación básica del lado del cliente
            if (code.includes('public class Plugin') && code.includes('Execute')) {
                alert('✓ Estructura básica correcta (validación completa en el servidor)');
            } else {
                alert('✗ El código debe incluir "public class Plugin" y un método "Execute"');
            }
        }
    }

    async handleCreatePlugin(event) {
        event.preventDefault();

        const plugin = {
            name: document.getElementById('pluginName').value,
            description: document.getElementById('pluginDescription').value,
            code: document.getElementById('pluginCode').value
        };

        try {
            const response = await fetch(`${API_BASE}/plugins`, {
                method: 'POST',
                headers: { ...this.getAuthHeaders(), 'Content-Type': 'application/json' },
                body: JSON.stringify(plugin)
            });

            if (response.ok) {
                alert('✓ Plugin creado exitosamente');
                this.navigate('plugins');
            } else {
                const error = await response.json();
                alert('✗ Error: ' + (error.message || 'No se pudo crear el plugin'));
            }
        } catch (error) {
            console.error('Error creating plugin:', error);
            alert('✗ Error de conexión');
        }
    }

    executePluginModal(pluginId) {
        this.currentPluginId = pluginId;
        document.getElementById('executeResult').classList.add('d-none');
        document.getElementById('executeParams').value = '[]';
        this.executeModal.show();
    }

    async executePlugin() {
        if (!this.currentPluginId) return;

        const paramsStr = document.getElementById('executeParams').value;
        let params = [];
        
        try {
            params = JSON.parse(paramsStr);
        } catch (error) {
            alert('✗ Parámetros JSON inválidos');
            return;
        }

        const resultDiv = document.getElementById('executeResult');
        resultDiv.classList.remove('d-none');
        resultDiv.textContent = 'Ejecutando...';
        resultDiv.className = 'alert alert-info';

        try {
            const response = await fetch(`${API_BASE}/plugins/${this.currentPluginId}/execute`, {
                method: 'POST',
                headers: { ...this.getAuthHeaders(), 'Content-Type': 'application/json' },
                body: JSON.stringify({ parameters: params })
            });

            const result = await response.json();

            if (response.ok && result.success) {
                resultDiv.textContent = '✓ Resultado: ' + JSON.stringify(result.result);
                resultDiv.className = 'alert alert-success';
            } else {
                resultDiv.textContent = '✗ Error: ' + (result.message || 'Error desconocido');
                resultDiv.className = 'alert alert-danger';
            }
        } catch (error) {
            resultDiv.textContent = '✗ Error de ejecución: ' + error.message;
            resultDiv.className = 'alert alert-danger';
        }
    }

    async togglePluginStatus(pluginId, isActive) {
        try {
            const response = await fetch(`${API_BASE}/plugins/${pluginId}`, {
                method: 'PUT',
                headers: { ...this.getAuthHeaders(), 'Content-Type': 'application/json' },
                body: JSON.stringify({ isActive })
            });

            if (response.ok) {
                this.loadPlugins();
            } else {
                alert('✗ Error al actualizar el plugin');
            }
        } catch (error) {
            console.error('Error updating plugin:', error);
            alert('✗ Error de conexión');
        }
    }

    async deletePlugin(pluginId) {
        if (!confirm('¿Está seguro de eliminar este plugin?')) return;

        try {
            const response = await fetch(`${API_BASE}/plugins/${pluginId}`, {
                method: 'DELETE',
                headers: this.getAuthHeaders()
            });

            if (response.ok) {
                this.loadPlugins();
            } else {
                alert('✗ Error al eliminar el plugin');
            }
        } catch (error) {
            console.error('Error deleting plugin:', error);
            alert('✗ Error de conexión');
        }
    }

    getAuthHeaders() {
        return {
            'Content-Type': 'application/json'
        };
    }

    escapeHtml(text) {
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }
}

// Toggle sidebar for mobile
function toggleSidebar() {
    document.getElementById('sidebar')?.classList.toggle('show');
}

// Initialize app
const auth = new Auth();
let app;

document.addEventListener('DOMContentLoaded', () => {
    app = new App();
});
