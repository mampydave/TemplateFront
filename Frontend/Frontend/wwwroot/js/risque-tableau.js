document.addEventListener('DOMContentLoaded', async () => {
    const loadingElement = document.getElementById('loading-indicerisque');
    const errorMessageElement = document.getElementById('error-message-indicerisque');
    const tableElement = document.getElementById('indiceRisqueRecapTable');

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');
    tableElement.innerHTML = ''; 

    try {

        if (!rawData || rawData.length === 0) {
            tableElement.innerHTML = '<p class="text-center py-4">Aucune donnée disponible pour les indices de risque.</p>';
            return;
        }

        const categories = [...new Set(rawData.map(d => d.IndiceRisqueName))].sort();
        const domaines = [...new Set(rawData.map(d => d.DomaineName))].sort();

        const colorNameMap = {
            'Rouge': 'RED',
            'Orange': 'ORANGE',
            'Jaune': 'YELLOW',
            'Vert': 'GREEN',
            'Bleu': 'BLUE',
        };

        const pivotedData = {};
        const categoryColors = {}; 
        categories.forEach(cat => {
            pivotedData[cat] = {};
            domaines.forEach(dom => {
                pivotedData[cat][dom] = 0; 
            });
            const itemWithColor = rawData.find(d => d.IndiceRisqueName === cat && d.CouleurName);
            if (itemWithColor && itemWithColor.CouleurName) {
                const frenchColor = itemWithColor.CouleurName;
                categoryColors[cat] = colorNameMap[frenchColor] || 'DEFAULT'; 
            } else {
                categoryColors[cat] = 'DEFAULT';
            }
        });

        rawData.forEach(item => {
            if (pivotedData[item.IndiceRisqueName] && pivotedData[item.IndiceRisqueName][item.DomaineName] !== undefined) {
                pivotedData[item.IndiceRisqueName][item.DomaineName] = item.Count;
            }
        });

        const grandTotalReports = rawData.reduce((sum, item) => sum + item.Count, 0);


        let tableHTML = `
                    <thead>
                        <tr>
                            <th rowspan="2" class="rounded-tl-lg">INDICE DE RISQUE</th>
                            ${domaines.map(dom => `<th colspan="2" class="text-center">${dom}</th>`).join('')}
                            <th rowspan="2">TOTAL</th>
                            <th rowspan="2" class="rounded-tr-lg">% GLOBAL</th>
                        </tr>
                        <tr>
                            ${domaines.map(() => `<th>Nb</th><th>%</th>`).join('')}
                        </tr>
                    </thead>
                    <tbody>
                `;


        categories.forEach(category => {
            let rowTotal = 0;
            domaines.forEach(dom => {
                rowTotal += pivotedData[category][dom];
            });

            const categoryCellClass = categoryColors[category] ? `cell-color-${categoryColors[category]}` : '';
            console.log(categoryCellClass),
      
            tableHTML += `<tr><td class="${categoryCellClass}">${category}</td>`;
            domaines.forEach(dom => {
                const count = pivotedData[category][dom];
                const percentage = rowTotal > 0 ? (count / rowTotal * 100).toFixed(1) : '0.0';
                tableHTML += `<td>${count}</td><td>${percentage}%</td>`;
            });
            const globalPercentage = grandTotalReports > 0 ? (rowTotal / grandTotalReports * 100).toFixed(1) : '0.0';
            tableHTML += `<td>${rowTotal}</td><td>${globalPercentage}%</td></tr>`;
        });

        tableHTML += `</tbody><tfoot>`;


        let totalCounts = {};
        domaines.forEach(dom => totalCounts[dom] = 0);
        rawData.forEach(item => {
            totalCounts[item.DomaineName] += item.Count;
        });

        tableHTML += `<tr class="total-row"><th>TOTAUX</th>`;
        domaines.forEach(dom => {
            const count = totalCounts[dom];
            const percentage = grandTotalReports > 0 ? (count / grandTotalReports * 100).toFixed(1) : '0.0';
            tableHTML += `<td>${count}</td><td>${percentage}%</td>`;
        });
        tableHTML += `<td>${grandTotalReports}</td><td>100.0%</td></tr>`;
        tableHTML += `</tfoot>`;

        tableElement.innerHTML = tableHTML;

    } catch (error) {
        console.error("Erreur lors de la récupération ou de la génération du récapitulatif des indices de risque:", error);
        errorMessageElement.textContent = `Impossible de charger les données : ${error.message}. Veuillez réessayer.`;
        errorMessageElement.classList.remove('hidden');
    } finally {
        loadingElement.classList.add('hidden');
    }
});