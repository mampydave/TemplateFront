class ReportFormManager {
    constructor() {
        this.currentStep = 0;
        this.formSteps = document.querySelectorAll('.form-step');
        this.nextBtn = document.getElementById('nextBtn');
        this.prevBtn = document.getElementById('prevBtn');
        this.submitBtn = document.getElementById('submitBtn');
        this.openRiskAssessmentBtn = document.getElementById('openRiskAssessmentModal');
        this.modal = document.getElementById('riskAssessmentModal');
        this.closeModalBtn = document.querySelector('.modal .close-btn');
        this.saveRiskAssessmentBtn = document.getElementById('saveRiskAssessment');
        this.riskAssessmentForm = document.getElementById('riskAssessmentForm');
        this.domaineSelect = document.getElementById('Report_DomaineId');
        this.materielsListContainer = document.getElementById('materiels-list');
        this.materielItemCounter = 0;
        this.selectedMateriels = [];
        this.init();
    }

    init() {
        this.bindEvents();
        this.generateMateriels();
        this.bindCheckboxEvents();
        this.loadDomaineUsers();
        this.showStep(this.currentStep);
    }

    decodeUnicode(str) {
        return str.replace(/\\u([\dA-F]{4})/gi, (match, grp) => {
            return String.fromCharCode(parseInt(grp, 16));
        });
    }

    bindEvents() {
        if (this.nextBtn) {
            this.nextBtn.addEventListener('click', () => {
                if (this.currentStep < this.formSteps.length - 1) {
                    this.currentStep++;
                    this.showStep(this.currentStep);
                }
            });
        }

        if (this.prevBtn) {
            this.prevBtn.addEventListener('click', () => {
                if (this.currentStep > 0) {
                    this.currentStep--;
                    this.showStep(this.currentStep);
                }
            });
        }

        if (this.openRiskAssessmentBtn) {
            this.openRiskAssessmentBtn.addEventListener('click', () => {
                this.openModal();
            });
        }

        if (this.closeModalBtn) {
            this.closeModalBtn.addEventListener('click', () => {
                this.closeModal();
            });
        }

        if (this.modal) {
            this.modal.addEventListener('click', (event) => {
                if (event.target === this.modal) {
                    this.closeModal();
                }
            });
        }

        if (this.saveRiskAssessmentBtn) {
            this.saveRiskAssessmentBtn.addEventListener('click', () => {
                this.saveRiskAssessment();
            });
        }

        if (this.domaineSelect && typeof USERS_BY_DOMAINE_API_URL !== 'undefined') {
            this.domaineSelect.addEventListener('change', () => {
                this.loadUsersForDomain(this.domaineSelect.value);
            });
        } else {
            console.warn("Éléments de sélection de domaine ou URL handler non définie.");
        }

        document.querySelectorAll('.step').forEach(step => {
            step.addEventListener('click', () => {
                const stepNumber = parseInt(step.dataset.step) - 1; 
                if (stepNumber <= this.currentStep) { 
                    this.currentStep = stepNumber;
                    this.showStep(stepNumber);
                }
            });
        });
    }

    bindCheckboxEvents() {
        if (this.materielsListContainer) {
            this.materielsListContainer.addEventListener('change', (e) => {
                if (e.target.type === 'checkbox' && e.target.getAttribute('name').startsWith('MaterielCheckbox-')) {
                    this.handleMaterielSelection(e);
                }
            });
        } else {
            console.error('materiels-list container not found');
        }
    }

    showStep(stepIndex) {
        if (stepIndex >= 0 && stepIndex < this.formSteps.length) {
            
            document.querySelectorAll('.step').forEach((step, index) => {
                step.classList.remove('active', 'completed');
                if (index === stepIndex) {
                    step.classList.add('active');
                } else if (index < stepIndex) {
                    step.classList.add('completed');
                }
            });

            this.formSteps.forEach((step, index) => {
                step.style.display = index === stepIndex ? 'block' : 'none';
                step.classList.toggle('active', index === stepIndex);
            });

            if (this.prevBtn) {
                this.prevBtn.style.display = stepIndex === 0 ? 'none' : 'inline-block';
            }
            if (this.nextBtn) {
                this.nextBtn.style.display = stepIndex === this.formSteps.length - 1 ? 'none' : 'inline-block';
            }
            if (this.submitBtn) {
                this.submitBtn.style.display = stepIndex === this.formSteps.length - 1 ? 'inline-block' : 'none';
            }
            this.currentStep = stepIndex;
        } else {
            console.error('Index de step invalide:', stepIndex);
        }
    }

    openModal() {
        if (this.modal) {
            this.modal.style.display = 'block';
        }
    }

    closeModal() {
        if (this.modal) {
            this.modal.style.display = 'none';
        }
    }

    saveRiskAssessment() {
        const graviteInputs = document.querySelectorAll('input[name^="GraviteAnswers"][type="radio"]:checked');
        const probabiliteInputs = document.querySelectorAll('input[name^="ProbabiliteAnswers"][type="radio"]:checked');
        const errorDiv = document.getElementById('riskAssessmentError');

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
        }
    }

    generateMateriels() {
        if (this.materielsListContainer) {
            this.materielsListContainer.innerHTML = '';
            if (typeof RAW_MATERIEL_CATEGORIES !== 'undefined' && RAW_MATERIEL_CATEGORIES !== null && RAW_MATERIEL_CATEGORIES.length > 0) {
                RAW_MATERIEL_CATEGORIES.forEach(materiel => {
                    const materielData = INITIAL_MATERIELS.find(m => m.MaterielCategorieId === materiel.Id);
                    const isChecked = materielData !== undefined;
                    const detailValue = materielData ? materielData.ValeurDetail || '' : '';
                    const div = document.createElement('div');
                    div.className = 'materiel-item';
                    div.innerHTML = `
                        <input type="checkbox" id="materiel-${materiel.Id}" data-materiel-category-id="${materiel.Id}" name="MaterielCheckbox-${materiel.Id}" ${isChecked ? 'checked' : ''}>
                        <label for="materiel-${materiel.Id}">${materiel.Nom}</label>
                        <input type="text" id="materiel-details-${materiel.Id}" data-id="${materiel.Id}" placeholder="Détails du matériel" style="display:${isChecked ? 'block' : 'none'};" value="${detailValue}" ${isChecked ? '' : 'disabled'}>
                        <input type="hidden" id="materiel-hidden-id-${materiel.Id}" value="${materiel.Id}" ${isChecked ? '' : 'disabled'}>
                    `;
                    this.materielsListContainer.appendChild(div);
                });
            } else {
                this.materielsListContainer.innerHTML = '<p>Aucune catégorie de matériel disponible.</p>';
            }
        }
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
            const hiddenIdInput = document.getElementById(`materiel-hidden-id-${materielId}`);
            detailInput.name = `Report.Materiels[${index}].ValeurDetail`;
            hiddenIdInput.name = `Report.Materiels[${index}].MaterielCategorieId`;
            hiddenIdInput.value = m.id;
        });
    }

    async loadUsersForDomain(selectedDomaineId) {
        const accesUtilisateursCheckboxes = document.getElementById('accesUtilisateursCheckboxes');
        console.log("loadUsers appelé avec domaineId:", selectedDomaineId);

        if (!selectedDomaineId) {
            accesUtilisateursCheckboxes.style.display = 'none';
            accesUtilisateursCheckboxes.innerHTML = '<p>-- Sélectionner un domaine pour voir les utilisateurs --</p>';
            return;
        }

        accesUtilisateursCheckboxes.innerHTML = '<p>Chargement...</p>';
        accesUtilisateursCheckboxes.style.display = 'block';

        try {
            const fetchUrl = `${USERS_BY_DOMAINE_API_URL}&domaineId=${selectedDomaineId}`.replace('&amp;', '&');
            console.log("Fetching users from URL:", fetchUrl);

            const response = await fetch(fetchUrl, {
                method: 'GET'
            });

            if (response.ok) {
                const users = await response.json();
                console.log("Users fetched:", users);
                this.generateUsersCheckboxes(users);
            } else {
                const errorText = await response.text();
                console.error('Erreur API:', response.status, errorText);
                accesUtilisateursCheckboxes.innerHTML = '<p>Erreur de chargement de l\'API</p>';
            }
        } catch (error) {
            console.error('Erreur réseau:', error);
            accesUtilisateursCheckboxes.innerHTML = '<p>Erreur réseau</p>';
        }
    }

    generateUsersCheckboxes(users) {
        const accesUtilisateursCheckboxes = document.getElementById('accesUtilisateursCheckboxes');
        accesUtilisateursCheckboxes.innerHTML = '';
        if (users.length > 0) {
            const itemsPerColumn = 4;
            const numColumns = Math.ceil(users.length / itemsPerColumn);
            for (let col = 0; col < numColumns; col++) {
                const column = document.createElement('div');
                column.className = 'checkbox-column';
                const startIndex = col * itemsPerColumn;
                const endIndex = Math.min(startIndex + itemsPerColumn, users.length);
                for (let i = startIndex; i < endIndex; i++) {
                    const user = users[i];
                    const isChecked = INITIAL_ACES_UTILISATEURS_IDS.includes(user.id);
                    const div = document.createElement('div');
                    div.className = 'checkbox-item';
                    div.innerHTML = `
                        <input type="checkbox" id="user-${user.id}" name="Report.AccesUtilisateursIds" value="${user.id}" ${isChecked ? 'checked' : ''} />
                        <label for="user-${user.id}">${user.email || user.nom || user.id}</label>
                    `;
                    column.appendChild(div);
                }
                accesUtilisateursCheckboxes.appendChild(column);
            }
        } else {
            accesUtilisateursCheckboxes.innerHTML = '<p>Aucun utilisateur disponible pour ce domaine.</p>';
        }
    }

    loadDomaineUsers() {
        if (this.domaineSelect && this.domaineSelect.value) {
            this.loadUsersForDomain(this.domaineSelect.value);
        } else {
            console.warn("Aucun domaine sélectionné initialement, vérifiez Report.DomaineId.");
        }
    }
}

document.addEventListener('DOMContentLoaded', () => {
    new ReportFormManager();
});