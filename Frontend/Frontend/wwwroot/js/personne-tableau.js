document.addEventListener('DOMContentLoaded', async () => {
    const loadingElement = document.getElementById('loading-personne');
    const errorMessageElement = document.getElementById('error-message-personne');
    const tableBody = document.getElementById('personneRecapTableBody');
    const tableFoot = document.getElementById('personneRecapTableFoot');

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');
    tableBody.innerHTML = '';
    tableFoot.innerHTML = ''; 

    try {

        if (!rawData || rawData.length === 0) {
            tableBody.innerHTML = '<tr><td colspan="4" class="text-center py-4">Aucune donnée disponible pour les personnes.</td></tr>';
            return;
        }

       const grandTotalReports = rawData.reduce((sum, item) => sum + item.Count, 0);

        rawData.forEach(item => {
            const tr = document.createElement('tr');
            const percentageOfTotal = grandTotalReports > 0 ? (item.Count / grandTotalReports * 100).toFixed(1) : '0.0';
            tr.innerHTML = `
                        <td>${item.PersonneName}</td>
                        <td>${item.Count}</td>
                        <td>${percentageOfTotal}%</td>
                        <td>${percentageOfTotal}%</td>
                    `;
            tableBody.appendChild(tr);
        });


        const totalRow = document.createElement('tr');
        totalRow.classList.add('total-row');
        totalRow.innerHTML = `
                    <th>TOTAL GÉNÉRAL</th>
                    <td>${grandTotalReports}</td>
                    <td>100.0%</td>
                    <td>100.0%</td>
                `;
        tableFoot.appendChild(totalRow);

    } catch (error) {
        console.error("Erreur lors de la récupération ou de la génération du récapitulatif des personnes:", error);
        errorMessageElement.textContent = `Impossible de charger les données : ${error.message}. Veuillez réessayer.`;
        errorMessageElement.classList.remove('hidden');
    } finally {
        loadingElement.classList.add('hidden');
    }
});