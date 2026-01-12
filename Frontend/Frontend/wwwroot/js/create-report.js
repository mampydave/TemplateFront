class ReportFormManager {
    constructor() {
        this.currentStep = 1;
        this.totalSteps = 4;
        this.formData = {};
        this.selectedMateriels = [];
        this.materielItemCounter = 0;

        this.init();
    }

    init() {
        this.bindEvents();
        this.initDateDefaults();
        this.initModalEvents();
        this.loadDomaineUsers();
        this.generateMateriels();
        this.bindCheckboxEvents();
        this.updateStepDisplay();
    }

    bindEvents() {
        document.getElementById('nextBtn')?.addEventListener('click', () => this.nextStep());
        document.getElementById('prevBtn')?.addEventListener('click', () => this.prevStep());
        document.getElementById('submitBtn')?.addEventListener('click', (e) => {
            e.preventDefault();
            this.submitForm();
        });

        document.getElementById('Report_DomaineId')?.addEventListener('change', (e) => {
            this.loadUsersForDomain(e.target.value);
        });

        document.querySelectorAll('.step').forEach(step => {
            step.addEventListener('click', () => {
                const stepNumber = parseInt(step.dataset.step);
                if (stepNumber <= this.getMaxAccessibleStep()) {
                    this.goToStep(stepNumber);
                }
            });
        });

        const form = document.getElementById('reportForm');
        if (form) {
            $(form).on('submit', (e) => {
                if ($(form).valid()) {
                    this.setLoadingState(true);
                }
            });

            $(document).ajaxComplete((event, xhr, settings) => {
                if (settings.url === form.action || settings.url.includes('/Report')) {
                    setTimeout(() => {
                        this.setLoadingState(false);
                    }, 300);
                }
            });

            $(document).ajaxError((event, xhr, settings) => {
                if (settings.url === form.action || settings.url.includes('/Report')) {
                    setTimeout(() => {
                        this.setLoadingState(false);
                    }, 300);
                }
            });
        }
    }

    setLoadingState(isLoading) {
        const submitBtn = document.getElementById('submitBtn');
        if (!submitBtn) return;

        if (isLoading) {
            submitBtn.classList.add('loading');
            submitBtn.disabled = true;

            const btnText = submitBtn.querySelector('span');
            const btnIcon = submitBtn.querySelector('i');

            if (btnText) {
                btnText.textContent = 'Soumission en cours...';
            }

            if (btnIcon) {
                btnIcon.className = 'fas fa-spinner fa-spin';
            }

            // Add accessibility attributes
            submitBtn.setAttribute('aria-busy', 'true');
            submitBtn.setAttribute('aria-label', 'Soumission en cours, veuillez patienter');
        } else {
            submitBtn.classList.remove('loading');
            submitBtn.disabled = false;

            // Restore original text and icon
            const btnText = submitBtn.querySelector('span');
            const btnIcon = submitBtn.querySelector('i');

            if (btnText) {
                btnText.textContent = 'Soumettre le rapport';
            }

            if (btnIcon) {
                btnIcon.className = 'fas fa-paper-plane';
            }

            // Remove accessibility attributes
            submitBtn.removeAttribute('aria-busy');
            submitBtn.setAttribute('aria-label', 'Soumettre le rapport');
        }
    }

    bindCheckboxEvents() {
        setTimeout(() => {
            const materielsListContainer = document.getElementById('materiels-list');
            console.log('Binding materiels-list events, container:', materielsListContainer);
            if (materielsListContainer) {
                materielsListContainer.addEventListener('change', (e) => {
                    console.log('Materiel checkbox changed:', e.target);
                    if (e.target.type === 'checkbox' && e.target.name.startsWith('MaterielCheckbox-')) {
                        this.handleMaterielSelection(e);
                    }
                });
            } else {
                console.error('materiels-list container not found');
            }

            const autresOperateursCheckboxes = document.getElementById('autresOperateursCheckboxes');
            console.log('Binding autresOperateursCheckboxes events, container:', autresOperateursCheckboxes);
            if (autresOperateursCheckboxes) {
                autresOperateursCheckboxes.addEventListener('change', (e) => {
                    console.log('Operateur checkbox changed:', e.target);
                    if (e.target.type === 'checkbox') {
                        this.handleCheckboxSelection(e, 'Report.AutresOperateursIds');
                    }
                });
            } else {
                console.error('autresOperateursCheckboxes container not found');
            }

            const autresPersonnesCheckboxes = document.getElementById('autresPersonnesCheckboxes');
            console.log('Binding autresPersonnesCheckboxes events, container:', autresPersonnesCheckboxes);
            if (autresPersonnesCheckboxes) {
                autresPersonnesCheckboxes.addEventListener('change', (e) => {
                    console.log('Personne checkbox changed:', e.target);
                    if (e.target.type === 'checkbox') {
                        this.handleCheckboxSelection(e, 'Report.AutresPersonnesIds');
                    }
                });
            } else {
                console.error('autresPersonnesCheckboxes container not found');
            }

            const accesUtilisateursCheckboxes = document.getElementById('accesUtilisateursCheckboxes');
            console.log('Binding accesUtilisateursCheckboxes events, container:', accesUtilisateursCheckboxes);
            if (accesUtilisateursCheckboxes) {
                accesUtilisateursCheckboxes.addEventListener('change', (e) => {
                    console.log('Utilisateur checkbox changed:', e.target);
                    if (e.target.type === 'checkbox') {
                        this.handleCheckboxSelection(e, 'Report.AccesUtilisateursIds');
                    }
                });
            } else {
                console.error('accesUtilisateursCheckboxes container not found');
            }
        }, 0);
    }

    initDateDefaults() {
        const today = new Date().toISOString().split('T')[0];
        const dateEvenement = document.querySelector('input[name="Report.DateEvenement"]');
        if (dateEvenement && !dateEvenement.value) dateEvenement.value = today;
    }

    initModalEvents() {
        const modal = document.getElementById('riskAssessmentModal');
        const openBtn = document.getElementById('openRiskAssessmentModal');
        const closeBtn = modal?.querySelector('.close-btn');
        const closeModalBtn = modal?.querySelector('.close-modal');
        const saveBtn = document.getElementById('saveRiskAssessment');

        openBtn?.addEventListener('click', () => {
            console.log('Open modal button clicked');
            this.openModal();
        });
        closeBtn?.addEventListener('click', () => {
            console.log('Close button clicked');
            this.closeModal();
        });
        closeModalBtn?.addEventListener('click', () => {
            console.log('Close modal button clicked');
            this.closeModal();
        });
        modal?.addEventListener('click', (event) => {
            console.log('Modal backdrop clicked:', event.target);
            if (event.target === modal) {
                this.closeModal();
            }
        });

        saveBtn?.addEventListener('click', () => {
            console.log('Save risk assessment clicked');
            this.saveRiskAssessment();
        });

        document.addEventListener('keydown', (e) => {
            if (e.key === 'Escape' && modal?.classList.contains('show')) {
                console.log('Escape key pressed');
                this.closeModal();
            }
        });
    }

    nextStep() {
        if (this.validateCurrentStep()) {
            if (this.currentStep < this.totalSteps) {
                this.currentStep++;
                this.updateStepDisplay();
            }
        }
    }

    prevStep() {
        if (this.currentStep > 1) {
            this.currentStep--;
            this.updateStepDisplay();
        }
    }

    goToStep(stepNumber) {
        if (stepNumber >= 1 && stepNumber <= this.totalSteps) {
            this.currentStep = stepNumber;
            this.updateStepDisplay();
        }
    }

    updateStepDisplay() {
        document.querySelectorAll('.step').forEach((step, index) => {
            const stepNumber = index + 1;
            step.classList.remove('active', 'completed');
            if (stepNumber === this.currentStep) {
                step.classList.add('active');
            } else if (stepNumber < this.currentStep) {
                step.classList.add('completed');
            }
        });

        document.querySelectorAll('.form-step').forEach((section, index) => {
            const stepNumber = index + 1;
            section.classList.remove('active');
            section.style.display = stepNumber === this.currentStep ? 'block' : 'none';
            if (stepNumber === this.currentStep) {
                section.classList.add('active');
            }
        });

        this.updateNavigationButtons();
    }

    updateNavigationButtons() {
        const prevBtn = document.getElementById('prevBtn');
        const nextBtn = document.getElementById('nextBtn');
        const submitBtn = document.getElementById('submitBtn');

        if (prevBtn) prevBtn.style.display = this.currentStep === 1 ? 'none' : 'inline-flex';
        if (nextBtn) nextBtn.style.display = this.currentStep === this.totalSteps ? 'none' : 'inline-flex';
        if (submitBtn) submitBtn.style.display = this.currentStep === this.totalSteps ? 'inline-flex' : 'none';
    }

    getMaxAccessibleStep() {
        return Math.min(this.currentStep + 1, this.totalSteps);
    }

    validateCurrentStep() {
        const currentStepElement = document.getElementById(`step${this.currentStep}`);
        const requiredFields = currentStepElement.querySelectorAll('[required], .form-control[data-required="true"]');
        let isValid = true;

        requiredFields.forEach(field => {
            this.clearFieldError(field);
            if (!field.value.trim()) {
                this.showFieldError(field, 'Ce champ est requis');
                isValid = false;
            }
        });

        return isValid;
    }

    showFieldError(field, message) {
        field.classList.add('is-invalid');
        let errorElement = field.parentNode.querySelector('.validation-error');
        if (!errorElement) {
            errorElement = document.createElement('span');
            errorElement.className = 'validation-error';
            field.parentNode.appendChild(errorElement);
        }
        errorElement.textContent = message;
        errorElement.style.display = 'block';
    }

    clearFieldError(field) {
        field.classList.remove('is-invalid');
        const errorElement = field.parentNode.querySelector('.validation-error');
        if (errorElement) errorElement.style.display = 'none';
    }

    loadDomaineUsers() {
        const domaineSelect = document.getElementById('Report_DomaineId');
        if (domaineSelect && domaineSelect.value) {
            this.loadUsersForDomain(domaineSelect.value);
        }
    }

    async loadUsersForDomain(domaineId) {
        const accesUtilisateursCheckboxes = document.getElementById('accesUtilisateursCheckboxes');
        const utilisateursGroup = document.getElementById('utilisateurs-group');
        if (!domaineId) {
            if (utilisateursGroup) utilisateursGroup.style.display = 'none';
            accesUtilisateursCheckboxes.innerHTML = '<p>-- Sélectionner un domaine pour voir les utilisateurs --</p>';
            return;
        }

        accesUtilisateursCheckboxes.innerHTML = '<p>Chargement...</p>';
        if (utilisateursGroup) utilisateursGroup.style.display = 'block';

        try {
            const fetchUrl = `${USERS_BY_DOMAINE_API_URL}&id=${domaineId}`;
            console.log("Fetching users from:", fetchUrl);
            const response = await fetch(fetchUrl, { method: 'GET' });
            if (response.ok) {
                const users = await response.json();
                this.generateUsersCheckboxes(users);
            } else {
                const errorText = await response.text();
                console.error('Erreur lors du chargement des utilisateurs. Réponse non JSON:', errorText);
                accesUtilisateursCheckboxes.innerHTML = '<p>Erreur de chargement</p>';
            }
        } catch (error) {
            console.error('Erreur réseau lors du chargement des utilisateurs:', error);
            accesUtilisateursCheckboxes.innerHTML = '<p>Erreur réseau</p>';
        }
    }

    generateUsersCheckboxes(users) {
        const container = document.getElementById('accesUtilisateursCheckboxes');
        container.innerHTML = '';

        if (users && users.length > 0) {
            const itemsPerColumn = 4;
            const numColumns = Math.ceil(users.length / itemsPerColumn);

            for (let col = 0; col < numColumns; col++) {
                const column = document.createElement('div');
                column.className = 'checkbox-column';
                const startIndex = col * itemsPerColumn;
                const endIndex = Math.min(startIndex + itemsPerColumn, users.length);

                for (let i = startIndex; i < endIndex; i++) {
                    const user = users[i];
                    const div = document.createElement('div');
                    div.className = 'checkbox-item';
                    div.innerHTML = `
                        <input type="checkbox" checked id="user-${user.id}" name="Report.AccesUtilisateursIds" value="${user.id}" />
                        <label for="user-${user.id}">${user.email}</label>
                    `;
                    column.appendChild(div);
                }
                container.appendChild(column);
            }
        } else {
            container.innerHTML = '<p class="empty-state">Aucun utilisateur disponible pour ce domaine.</p>';
        }
    }

    generateMateriels() {
        const container = document.getElementById('materiels-list');
        container.innerHTML = '';

        if (typeof RAW_MATERIEL_CATEGORIES === 'undefined' || !RAW_MATERIEL_CATEGORIES || RAW_MATERIEL_CATEGORIES.length === 0) {
            container.innerHTML = '<p class="empty-state">Aucune catégorie de matériel disponible.</p>';
            return;
        }

        RAW_MATERIEL_CATEGORIES.forEach((materiel) => {
            const div = document.createElement('div');
            div.className = 'materiel-item';
            div.innerHTML = `
                <input type="checkbox" id="materiel-${materiel.Id}" data-materiel-category-id="${materiel.Id}" name="MaterielCheckbox-${materiel.Id}">
                <label for="materiel-${materiel.Id}">${materiel.Nom}</label>
                <input type="text" id="materiel-details-${materiel.Id}" data-id="${materiel.Id}" placeholder="Détails du matériel" style="display:none;" disabled>
                <input type="hidden" id="materiel-hidden-id-${materiel.Id}" disabled>
            `;
            container.appendChild(div);
        });
    }

    handleMaterielSelection(e) {
        const materielId = e.target.dataset.materielCategoryId;
        const detailInput = document.getElementById(`materiel-details-${materielId}`);
        const hiddenIdInput = document.getElementById(`materiel-hidden-id-${materielId}`);

        if (e.target.checked) {
            detailInput.style.display = 'block';
            detailInput.disabled = false;
            hiddenIdInput.disabled = false;
            this.selectedMateriels.push({ id: materielId, index: this.selectedMateriels.length });
        } else {
            detailInput.style.display = 'none';
            detailInput.disabled = true;
            detailInput.value = '';
            hiddenIdInput.disabled = true;
            this.selectedMateriels = this.selectedMateriels.filter(m => m.id !== materielId);
        }

        this.selectedMateriels.forEach((m, index) => {
            const detailInput = document.getElementById(`materiel-details-${m.id}`);
            const hiddenIdInput = document.getElementById(`materiel-hidden-id-${m.id}`);
            detailInput.name = `Report.Materiels[${index}].ValeurDetail`;
            hiddenIdInput.name = `Report.Materiels[${index}].MaterielCategorieId`;
            hiddenIdInput.value = m.id;
        });
    }

    handleCheckboxSelection(e, fieldName) {
        const checkboxes = document.querySelectorAll(`input[name="${fieldName}"]:checked`);
        this.formData[fieldName] = Array.from(checkboxes).map(cb => cb.value);
        console.log(`Selected ${fieldName}:`, this.formData[fieldName]);
    }

    openModal() {
        const modal = document.getElementById('riskAssessmentModal');
        if (modal) {
            console.log('Opening modal, modal found:', modal);
            const dialog = modal.querySelector('.modal-dialog');
            if (dialog) {
                console.log('Modal dialog found:', dialog);
                dialog.style.display = 'block';
            } else {
                console.error('Modal dialog not found');
            }
            modal.classList.add('show');
            modal.style.display = 'block';
            document.body.style.overflow = 'hidden';
        } else {
            console.error('Modal element not found');
        }
    }

    closeModal() {
        const modal = document.getElementById('riskAssessmentModal');
        if (modal) {
            console.log('Closing modal');
            modal.classList.remove('show');
            modal.style.display = 'none';
            document.body.style.overflow = '';
        }
    }

    decodeUnicode(str) {
        return str.replace(/\\u([\dA-F]{4})/gi, (match, grp) => {
            return String.fromCharCode(parseInt(grp, 16));
        });
    }

    saveRiskAssessment() {
        const form = document.getElementById('riskAssessmentForm');
        const errorDiv = document.getElementById('riskAssessmentError');
        const graviteInputs = document.querySelectorAll('input[name^="GraviteAnswers"][type="radio"]:checked');
        const probabiliteInputs = document.querySelectorAll('input[name^="ProbabiliteAnswers"][type="radio"]:checked');

        if (graviteInputs.length === QUESTION_MAPPINGS.Gravite.length && probabiliteInputs.length === QUESTION_MAPPINGS.Probabilite.length) {
            errorDiv.style.display = 'none';
            graviteInputs.forEach((input, index) => {
                document.getElementById(`gravite-hidden-question-${index}`).value = QUESTION_MAPPINGS.Gravite[index].QuestionKey;
                document.getElementById(`gravite-hidden-answer-${index}`).value = this.decodeUnicode(input.value);
            });
            probabiliteInputs.forEach((input, index) => {
                document.getElementById(`probabilite-hidden-question-${index}`).value = QUESTION_MAPPINGS.Probabilite[index].QuestionKey;
                document.getElementById(`probabilite-hidden-answer-${index}`).value = this.decodeUnicode(input.value);
            });
            console.log('Évaluation des risques validée!');
            this.closeModal();
        } else {
            errorDiv.style.display = 'block';
            errorDiv.textContent = 'Veuillez répondre à toutes les questions.';
        }
    }

    submitForm() {
        const form = document.getElementById('reportForm');
        if (this.validateCurrentStep()) {
            form.submit();
        }
    }
}

document.addEventListener('DOMContentLoaded', () => {
    new ReportFormManager();
});