class EntityService {
    constructor() {
        this.currentEntity = null;
        this.currentEntityData = [];
        this.currentPage = 1;
        this.itemsPerPage = 10;
        this.totalItems = 0;
        this.currentView = 'list';
        this.isEditMode = false;
    }

    initialize() {
        document.addEventListener('DOMContentLoaded', () => {
            this.initializeEventListeners();
            this.loadFavorites();
        });
    }

    initializeEventListeners() {
        document.getElementById('itemForm')?.addEventListener('submit', (e) => this.handleItemSubmit(e));
        document.getElementById('entityModal')?.addEventListener('click', (e) => {
            if (e.target === this) this.closeEntityModal();
        });
        document.addEventListener('keydown', (e) => {
            if (e.key === 'Escape' && document.getElementById('entityModal').classList.contains('show')) {
                this.closeEntityModal();
            }
        });
    }

    getAntiForgeryToken() {
        let token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

        if (!token) {
            token = document.querySelector('meta[name="csrf-token"]')?.getAttribute('content');
        }

        if (!token) {
            const cookies = document.cookie.split(';');
            for (let cookie of cookies) {
                const [name, value] = cookie.trim().split('=');
                if (name === '.AspNetCore.Antiforgery' || name.includes('RequestVerificationToken')) {
                    token = value;
                    break;
                }
            }
        }

        return token;
    }

    async loadEntityData(entityName, page = 1) {
        this.currentEntity = entityName;
        this.currentPage = page;
        const config = entityConfigs[entityName];
        if (!config) {
            this.showToast(`Configuration introuvable pour ${entityName}`, 'error');
            return;
        }
        document.getElementById('modalEntityName').textContent = config.displayName;
        document.getElementById('modalIcon').className = config.icon;
        document.getElementById('entityModal').classList.add('show');
        document.body.style.overflow = 'hidden';

        try {
            const response = await fetch(`/Settings?handler=LoadEntityData&entityName=${entityName}&page=${page}&pageSize=${this.itemsPerPage}`, {
                method: 'GET',
                headers: {
                    'Content-Type': 'application/json',
                    'Accept': 'application/json'
                },
                credentials: 'include'
            });

            if (!response.ok) {
                const errorData = await response.json().catch(() => ({}));
                const errorMessage = errorData.error || `Erreur ${response.status}: ${response.statusText}`;
                throw new Error(errorMessage);
            }

            const data = await response.json();

            if (!data || (!Array.isArray(data.items) && !Array.isArray(data))) {
                throw new Error('Les données reçues ne sont pas un tableau valide');
            }

            this.currentEntityData = Array.isArray(data) ? data : data.items;
            this.totalItems = Array.isArray(data) ? data.length : (data.totalCount || data.items.length);

            this.renderEntityItems();
            this.updatePagination();
        } catch (error) {
            this.showToast(error.message || 'Erreur lors du chargement des données', 'error');
        }
    }

    async saveItem(item) {
        console.log('saveItem called with:', JSON.stringify(item, null, 2));

        try {

            if (!item || typeof item.Id !== 'number' || !item.Nom || typeof item.Nom !== 'string') {
                throw new Error('Invalid data for save: Id must be a number and Nom must be a non-empty string');
            }

            const url = `/Settings?handler=SaveEntity&entityName=${encodeURIComponent(this.currentEntity)}`;

            const headers = {
                'Content-Type': 'application/json',
                'Accept': 'application/json'
            };

            const antiForgeryToken = this.getAntiForgeryToken();
            if (antiForgeryToken) {
                headers['RequestVerificationToken'] = antiForgeryToken;
                
                headers['X-CSRF-TOKEN'] = antiForgeryToken;
            }

            console.log('Request URL:', url);
            console.log('Request headers:', headers);
            console.log('Request body:', JSON.stringify({ Id: item.Id, Nom: item.Nom }));

            const response = await fetch(url, {
                method: 'POST',
                headers: headers,
                body: JSON.stringify({ Id: item.Id, Nom: item.Nom }),
                credentials: 'same-origin' 
            });

            console.log('Response status:', response.status, response.statusText);

            for (let [key, value] of response.headers) {
                console.log(`Response header - ${key}: ${value}`);
            }

            if (!response.ok) {
                let errorMessage;
                const contentType = response.headers.get('content-type');

                if (contentType && contentType.includes('application/json')) {
                    try {
                        const errorData = await response.json();
                        errorMessage = errorData.error || errorData.message || `Error ${response.status}: ${response.statusText}`;
                    } catch {
                        errorMessage = await response.text();
                    }
                } else {
                    errorMessage = await response.text();
                }

                console.error('Error response:', errorMessage);
                throw new Error(errorMessage || `Error ${response.status}: ${response.statusText}`);
            }

            const result = await response.json();
            console.log('Save response data:', JSON.stringify(result, null, 2));

            if (item.Id === 0) {
                this.currentEntityData.push(result);
                this.totalItems += 1;
                this.showToast('Élément ajouté avec succès', 'success');
            } else {
                const index = this.currentEntityData.findIndex(i => (i.Id || i.id) === item.Id);
                if (index !== -1) {
                    this.currentEntityData[index] = result;
                }
                this.showToast('Élément modifié avec succès', 'success');
            }

            this.renderEntityItems();
            this.updatePagination();
            this.cancelItemEdit();
            this.updateEntityCard();
            return result;
        } catch (error) {
            console.error('Error in saveItem:', error);
            this.showToast(error.message || 'Erreur lors de la sauvegarde', 'error');
            return null;
        }
    }

    async deleteItem(id, nom) {
        if (!confirm(`Êtes-vous sûr de vouloir supprimer "${nom}" ?`)) {
            return;
        }
        try {
            const headers = {
                'Content-Type': 'application/json'
            };

            const antiForgeryToken = this.getAntiForgeryToken();
            if (antiForgeryToken) {
                headers['RequestVerificationToken'] = antiForgeryToken;
                headers['X-CSRF-TOKEN'] = antiForgeryToken;
            }

            const response = await fetch(`/Settings?handler=DeleteEntity&entityName=${this.currentEntity}&id=${id}`, {
                method: 'POST',
                headers: headers,
                credentials: 'same-origin'
            });

            if (response.ok) {
                this.currentEntityData = this.currentEntityData.filter(item =>
                    (item.Id || item.id) !== id
                );
                this.totalItems -= 1;
                this.renderEntityItems();
                this.updatePagination();
                this.updateEntityCard();
                this.showToast('Élément supprimé avec succès', 'success');
            } else {
                const error = await response.json().catch(() => ({ error: 'Erreur lors de la suppression' }));
                throw new Error(error.error || 'Erreur lors de la suppression');
            }
        } catch (error) {
            this.showToast(error.message, 'error');
        }
    }

    handleGlobalSearch(query) {
        const searchClear = document.querySelector('.search-clear');
        searchClear.style.display = query ? 'block' : 'none';

        const cards = document.querySelectorAll('.entity-card');
        cards.forEach(card => {
            const entityName = card.querySelector('h3').textContent.toLowerCase();
            const description = card.querySelector('p').textContent.toLowerCase();
            const isVisible = entityName.includes(query.toLowerCase()) || description.includes(query.toLowerCase());
            card.style.display = isVisible ? 'block' : 'none';
        });
    }

    clearGlobalSearch() {
        document.getElementById('globalSearch').value = '';
        document.querySelector('.search-clear').style.display = 'none';
        document.querySelectorAll('.entity-card').forEach(card => {
            card.style.display = 'block';
        });
    }

    filterEntities(filter) {
        document.querySelectorAll('.filter-btn').forEach(btn => {
            btn.classList.remove('active');
        });
        document.querySelector(`[data-filter="${filter}"]`).classList.add('active');

        const cards = document.querySelectorAll('.entity-card');
        const now = new Date();
        const weekAgo = new Date(now.getTime() - 7 * 24 * 60 * 60 * 1000);

        cards.forEach(card => {
            let isVisible = true;
            switch (filter) {
                case 'recent':
                    const lastModified = new Date(card.dataset.lastModified);
                    isVisible = lastModified >= weekAgo;
                    break;
                case 'favorites':
                    isVisible = card.classList.contains('favorite');
                    break;
                case 'all':
                default:
                    isVisible = true;
                    break;
            }
            card.style.display = isVisible ? 'block' : 'none';
        });
    }

    toggleFavorite(entityName) {
        const card = document.querySelector(`[data-entity="${entityName.toLowerCase()}"]`);
        const btn = card.querySelector('.action-btn i.fa-star');
        card.classList.toggle('favorite');
        btn.classList.toggle('fas');
        btn.classList.toggle('far');
        this.saveFavorites();
        this.showToast(card.classList.contains('favorite') ? 'Ajouté aux favoris' : 'Retiré des favoris', 'success');
    }

    saveFavorites() {
        const favorites = Array.from(document.querySelectorAll('.entity-card.favorite'))
            .map(card => card.dataset.entity);
        localStorage.setItem('entityFavorites', JSON.stringify(favorites));
    }

    loadFavorites() {
        const favorites = JSON.parse(localStorage.getItem('entityFavorites') || '[]');
        favorites.forEach(entityName => {
            const card = document.querySelector(`[data-entity="${entityName}"]`);
            if (card) {
                card.classList.add('favorite');
                card.querySelector('.action-btn i.fa-star').classList.replace('far', 'fas');
            }
        });
    }

    openEntityConfig(entityName) {
        this.loadEntityData(entityName, 1);
    }

    closeEntityModal() {
        document.getElementById('entityModal').classList.remove('show');
        document.body.style.overflow = '';
        this.currentEntity = null;
        this.currentEntityData = [];
        this.totalItems = 0;
        this.currentPage = 1;
        this.cancelItemEdit();
    }

    addNewItem() {
        this.isEditMode = false;
        document.getElementById('itemId').value = '0';
        document.getElementById('itemName').value = '';
        document.getElementById('submitButtonText').textContent = 'Ajouter';
        document.getElementById('itemFormContainer').style.display = 'block';
        document.getElementById('itemName').focus();
    }

    editItem(id, nom) {
        this.isEditMode = true;
        document.getElementById('itemId').value = id;
        document.getElementById('itemName').value = nom;
        document.getElementById('submitButtonText').textContent = 'Modifier';
        document.getElementById('itemFormContainer').style.display = 'block';
        document.getElementById('itemName').focus();
    }

    cancelItemEdit() {
        document.getElementById('itemFormContainer').style.display = 'none';
        document.getElementById('itemForm').reset();
        this.clearFormErrors();
    }

    async handleItemSubmit(e) {
        e.preventDefault();
        const formData = new FormData(e.target);
        const item = {
            Id: parseInt(formData.get('Id')),
            Nom: formData.get('Nom').trim()
        };

        if (this.validateItem(item)) {
            await this.saveItem(item);
        }
    }

    validateItem(item) {
        this.clearFormErrors();
        let isValid = true;

        if (!item.Nom || item.Nom.length === 0) {
            this.showFieldError('nameError', 'Le nom est obligatoire');
            isValid = false;
        } else if (item.Nom.length > 100) {
            this.showFieldError('nameError', 'Le nom ne peut pas dépasser 100 caractères');
            isValid = false;
        } else {
            const existingItem = this.currentEntityData.find(i => {
                const itemNom = i.Nom || i.nom;
                const itemId = i.Id || i.id;

                return itemNom &&
                    itemNom.toLowerCase() === item.Nom.toLowerCase() &&
                    itemId !== item.Id;
            });

            if (existingItem) {
                this.showFieldError('nameError', 'Ce nom existe déjà');
                isValid = false;
            }
        }
        return isValid;
    }

    showFieldError(fieldId, message) {
        const errorDiv = document.getElementById(fieldId);
        errorDiv.textContent = message;
        errorDiv.style.display = 'block';
    }

    clearFormErrors() {
        document.querySelectorAll('.form-error').forEach(error => {
            error.textContent = '';
            error.style.display = 'none';
        });
    }

    renderEntityItems() {
        const container = document.getElementById('entityItemsList');
        if (!container) {
            this.showToast('Erreur : conteneur introuvable', 'error');
            return;
        }

        const template = document.getElementById(this.currentView === 'list' ? 'listItemTemplate' : 'gridItemTemplate');
        if (!template) {
            this.showToast('Erreur : template introuvable', 'error');
            return;
        }

        container.innerHTML = '';
        container.className = `entity-items ${this.currentView}-view`;

        this.currentEntityData.forEach(item => {
            const itemId = item.Id || item.id;
            const itemNom = item.Nom || item.nom;

            if (!itemId || !itemNom) {
                return;
            }

            const html = template.innerHTML
                .replace(/\{\{id\}\}/g, itemId)
                .replace(/\{\{nom\}\}/g, itemNom);
            const div = document.createElement('div');
            div.innerHTML = html;
            container.appendChild(div.firstElementChild);
        });
    }

    switchView(view) {
        this.currentView = view;
        document.querySelectorAll('.view-btn').forEach(btn => {
            btn.classList.remove('active');
        });
        document.querySelector(`[data-view="${view}"]`).classList.add('active');
        this.renderEntityItems();
    }

    filterEntityItems(query) {
        if (!query) {
            this.renderEntityItems();
            document.getElementById('paginationContainer').style.display = 'flex';
            return;
        }

        const filteredData = this.currentEntityData.filter(item => {
            const itemNom = item.Nom || item.nom;
            return itemNom && itemNom.toLowerCase().includes(query.toLowerCase());
        });

        const container = document.getElementById('entityItemsList');
        const template = document.getElementById(this.currentView === 'list' ? 'listItemTemplate' : 'gridItemTemplate');
        container.innerHTML = '';

        filteredData.forEach(item => {
            const itemId = item.Id || item.id;
            const itemNom = item.Nom || item.nom;

            const html = template.innerHTML
                .replace(/\{\{id\}\}/g, itemId)
                .replace(/\{\{nom\}\}/g, itemNom);
            const div = document.createElement('div');
            div.innerHTML = html;
            container.appendChild(div.firstElementChild);
        });

        document.getElementById('paginationContainer').style.display = query ? 'none' : 'flex';
    }

    updatePagination() {
        const totalPages = Math.ceil(this.totalItems / this.itemsPerPage);
        document.getElementById('paginationInfo').textContent =
            `${this.totalItems} élément${this.totalItems !== 1 ? 's' : ''}`;

        const paginationControls = document.getElementById('paginationControls');
        paginationControls.innerHTML = '';

        if (totalPages <= 1) {
            document.getElementById('paginationContainer').style.display = 'none';
            return;
        }

        document.getElementById('paginationContainer').style.display = 'flex';

        const prevBtn = document.createElement('button');
        prevBtn.className = 'pagination-btn';
        prevBtn.innerHTML = '<i class="fas fa-chevron-left"></i>';
        prevBtn.disabled = this.currentPage === 1;
        prevBtn.onclick = () => this.changePage(this.currentPage - 1);
        paginationControls.appendChild(prevBtn);

        for (let i = 1; i <= totalPages; i++) {
            const pageBtn = document.createElement('button');
            pageBtn.className = `pagination-btn ${i === this.currentPage ? 'active' : ''}`;
            pageBtn.textContent = i;
            pageBtn.onclick = () => this.changePage(i);
            paginationControls.appendChild(pageBtn);
        }

        const nextBtn = document.createElement('button');
        nextBtn.className = 'pagination-btn';
        nextBtn.innerHTML = '<i class="fas fa-chevron-right"></i>';
        nextBtn.disabled = this.currentPage === totalPages;
        nextBtn.onclick = () => this.changePage(this.currentPage + 1);
        paginationControls.appendChild(nextBtn);
    }

    changePage(page) {
        if (page < 1 || page > Math.ceil(this.totalItems / this.itemsPerPage)) {
            return;
        }
        this.loadEntityData(this.currentEntity, page);
    }

    updateEntityCard() {
        const card = document.querySelector(`[data-entity="${this.currentEntity.toLowerCase()}"]`);
        if (card) {
            const countSpan = card.querySelector('.item-count');
            countSpan.textContent = `${this.totalItems} éléments`;
            const statValue = card.querySelector('.stat-value');
            if (statValue) {
                statValue.textContent = this.totalItems;
            }
        }
    }

    refreshEntityData() {
        this.loadEntityData(this.currentEntity, this.currentPage);
        this.showToast('Données actualisées', 'info');
    }

    exportEntityData() {
        if (!this.currentEntityData.length) {
            this.showToast('Aucune donnée à exporter', 'warning');
            return;
        }

        const dataStr = JSON.stringify(this.currentEntityData, null, 2);
        const dataBlob = new Blob([dataStr], { type: 'application/json' });
        const link = document.createElement('a');
        link.href = URL.createObjectURL(dataBlob);
        link.download = `${this.currentEntity}_export.json`;
        link.click();
        this.showToast('Export terminé', 'success');
    }

    exportAllData() {
        this.showToast('Export en cours...', 'info');
    }

    importData() {
        this.showToast('Fonctionnalité d\'import à venir', 'info');
    }

    showToast(message, type = 'info') {
        let container = document.getElementById('toastContainer');
        if (!container) {
            container = document.createElement('div');
            container.id = 'toastContainer';
            container.style.cssText = `
                position: fixed;
                top: 20px;
                right: 20px;
                z-index: 9999;
                max-width: 400px;
            `;
            document.body.appendChild(container);
        }

        const toast = document.createElement('div');
        toast.className = `toast toast-${type}`;

        const icons = {
            success: 'fas fa-check-circle',
            error: 'fas fa-exclamation-circle',
            warning: 'fas fa-exclamation-triangle',
            info: 'fas fa-info-circle'
        };

        toast.style.cssText = `
            display: flex;
            align-items: center;
            gap: 10px;
            padding: 15px;
            margin-bottom: 10px;
            border-radius: 8px;
            color: white;
            font-weight: 500;
            box-shadow: 0 4px 12px rgba(0,0,0,0.3);
            animation: slideIn 0.3s ease-out;
            position: relative;
            min-width: 300px;
            background-color: ${type === 'success' ? '#28a745' :
                type === 'error' ? '#dc3545' :
                    type === 'warning' ? '#ffc107' : '#17a2b8'};
        `;

        toast.innerHTML = `
            <i class="${icons[type]}" style="font-size: 18px; flex-shrink: 0;"></i>
            <span style="flex: 1; word-wrap: break-word;">${message}</span>
            <button onclick="this.parentElement.remove()" 
                    style="background: none; border: none; color: white; cursor: pointer; 
                           font-size: 18px; padding: 0; margin-left: 10px; 
                           width: 24px; height: 24px; display: flex; 
                           align-items: center; justify-content: center;"
                    title="Fermer">
                <i class="fas fa-times"></i>
            </button>
        `;

        if (!document.getElementById('toast-styles')) {
            const style = document.createElement('style');
            style.id = 'toast-styles';
            style.textContent = `
                @keyframes slideIn {
                    from { transform: translateX(100%); opacity: 0; }
                    to { transform: translateX(0); opacity: 1; }
                }
                @keyframes slideOut {
                    from { transform: translateX(0); opacity: 1; }
                    to { transform: translateX(100%); opacity: 0; }
                }
                .toast.removing {
                    animation: slideOut 0.3s ease-in forwards;
                }
            `;
            document.head.appendChild(style);
        }

        container.appendChild(toast);

        setTimeout(() => {
            if (toast.parentElement) {
                toast.classList.add('removing');
                setTimeout(() => {
                    if (toast.parentElement) {
                        toast.remove();
                    }
                }, 300);
            }
        }, 5000);

        console.log(`Toast (${type}):`, message);
    }
}

const entityService = new EntityService();
entityService.initialize();