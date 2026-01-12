Chart.register(ChartDataLabels);


function getChartColors(numColors) {
    const backgroundColors = [
        'rgba(54, 162, 235, 0.8)',  
        'rgba(255, 99, 132, 0.8)',   
        'rgba(255, 206, 86, 0.8)',  
        'rgba(75, 192, 192, 0.8)',   
        'rgba(153, 102, 255, 0.8)',  
        'rgba(255, 159, 64, 0.8)',  
        'rgba(199, 199, 199, 0.8)',  
        'rgba(83, 109, 254, 0.8)',   
        'rgba(255, 205, 86, 0.8)'    
    ];

    const borderColors = [
        'rgb(54, 162, 235)',
        'rgb(255, 99, 132)',
        'rgb(255, 206, 86)',
        'rgb(75, 192, 192)',
        'rgb(153, 102, 255)',
        'rgb(255, 159, 64)',
        'rgb(199, 199, 199)',
        'rgb(83, 109, 254)',
        'rgb(255, 205, 86)'
    ];

    const resultBackground = [];
    const resultBorder = [];

    for (let i = 0; i < numColors; i++) {
        resultBackground.push(backgroundColors[i % backgroundColors.length]);
        resultBorder.push(borderColors[i % borderColors.length]);
    }

    return {
        background: resultBackground,
        border: resultBorder
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const loadingElement = document.getElementById('loading-chart-2');
    const errorMessageElement = document.getElementById('error-message-chart-2');
    const chartContainer = document.querySelector('#chart-container-2');
    const legendTableWrapper = document.getElementById('legend-table-wrapper-2');
    const legendTableHead = document.getElementById('legend-table-head-2');
    const legendTableBody = document.getElementById('legend-table-body-2');

    chartContainer.style.display = 'none';
    legendTableWrapper.classList.add('hidden');

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');
    console.log('rawData2:', rawData2);

    try {
        if (!rawData2 || rawData2.length === 0) {
            errorMessageElement.textContent = 'Aucune donnée disponible pour ce tableau de bord.';
            errorMessageElement.classList.remove('hidden');
            return;
        }

        const allEventCategoryNames = rawData2.map(d => (d.CodeCategorieName && d.CodeCategorieName !== '') ? d.CodeCategorieName : 'Non Spécifié');
        const allDomaineNames = rawData2.map(d => (d.DomaineName && d.DomaineName !== '') ? d.DomaineName : 'Non Spécifié');

        const eventCategories = [...new Set(allEventCategoryNames)].sort();
        const domains = [...new Set(allDomaineNames)].sort();

        console.log('Event Categories:', eventCategories);
        console.log('Domains:', domains);

        const categoryTotals = {};
        rawData2.forEach(item => {
            const category = (item.CodeCategorieName && item.CodeCategorieName !== '') ? item.CodeCategorieName : 'Non Spécifié';
            categoryTotals[category] = (categoryTotals[category] || 0) + item.Count;
        });

        const datasets = [];
        const allColors = getChartColors(domains.length);

        console.log('Generated colors:', allColors);

        domains.forEach((domaine, index) => {
            const dataForDomain = eventCategories.map(category => {
                const item = rawData2.find(d => {
                    const dCategoryName = (d.CodeCategorieName && d.CodeCategorieName !== '') ? d.CodeCategorieName : 'Non Spécifié';
                    const dDomaineName = (d.DomaineName && d.DomaineName !== '') ? d.DomaineName : 'Non Spécifié';
                    return dCategoryName === category && dDomaineName === domaine;
                });
                const count = item ? item.Count : 0;
                const totalForCategory = categoryTotals[category];
                return totalForCategory > 0 ? (count / totalForCategory * 100) : 0;
            });


            const bgColor = allColors.background[index] || 'rgba(128, 128, 128, 0.8)';
            const borderColor = allColors.border[index] || 'rgb(128, 128, 128)';

            datasets.push({
                label: domaine,
                data: dataForDomain,
                backgroundColor: bgColor,
                borderColor: borderColor,
                borderWidth: 1,
                stack: 'EventPercentages',
                datalabels: {
                    formatter: function (value, context) {
                        return value > 0.0 && value !== 100.0 ? value.toFixed(1) + '%' : '';
                    },
                    color: '#fff',
                    font: {
                        weight: 'bold',
                        size: 9
                    },
                    anchor: 'center',
                    align: 'center',
                    display: function (context) {
                        const dataValue = context.dataset.data[context.dataIndex];
                        const hasOtherSegments = context.chart.data.datasets.some(ds => ds !== context.dataset && ds.data[context.dataIndex] > 0);
                        return dataValue > 3 || (dataValue === 100 && !hasOtherSegments);
                    }
                }
            });
        });

        const ctx = document.getElementById('evenementsStacked100Chart-2').getContext('2d');
        new Chart(ctx, {
            type: 'bar',
            data: {
                labels: eventCategories,
                datasets: datasets
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    title: { display: false },
                    tooltip: {
                        mode: 'index',
                        intersect: false,
                        callbacks: {
                            label: function (context) {
                                let label = context.dataset.label || '';
                                if (label) label += ': ';
                                if (context.parsed.y !== null) {
                                    label += context.parsed.y.toFixed(1) + '%';
                                }
                                return label;
                            }
                        }
                    },
                    legend: { display: false },
                    datalabels: {}
                },
                scales: {
                    x: {
                        stacked: true,
                        title: {
                            display: true,
                            text: 'Catégorie d\'Événement',
                            font: { size: 14, weight: 'bold' },
                            color: '#333'
                        },
                        ticks: {
                            color: '#666',
                            font: { size: 10 },
                            maxRotation: 45, 
                            minRotation: 0
                        },
                        grid: { color: '#e0e0e0' }
                    },
                    y: {
                        stacked: true,
                        title: {
                            display: true,
                            text: 'Pourcentage',
                            font: { size: 14, weight: 'bold' },
                            color: '#333'
                        },
                        min: 0,
                        max: 100,
                        ticks: {
                            beginAtZero: true,
                            color: '#666',
                            callback: function (value) {
                                return value + '%';
                            }
                        },
                        grid: { color: '#e0e0e0' }
                    }
                }
            }
        });

        chartContainer.style.display = 'block';


        legendTableHead.innerHTML = '';
        legendTableBody.innerHTML = '';


        let headerRow = document.createElement('tr');
        let thDomaine = document.createElement('th');
        thDomaine.textContent = 'DOMAINE';
        thDomaine.style.minWidth = '100px'; 
        thDomaine.style.position = 'sticky';
        thDomaine.style.left = '0';
        thDomaine.style.backgroundColor = '#f8f9fa';
        thDomaine.style.zIndex = '10';
        headerRow.appendChild(thDomaine);

        eventCategories.forEach(category => {
            let thCategory = document.createElement('th');
            thCategory.textContent = category;
            thCategory.style.minWidth = '80px';
            thCategory.style.maxWidth = '120px'; 
            thCategory.style.wordWrap = 'break-word'; 
            thCategory.style.fontSize = '12px'; 
            headerRow.appendChild(thCategory);
        });
        legendTableHead.appendChild(headerRow);

      
        domains.forEach((domaine, domainIndex) => {
            let tr = document.createElement('tr');

            let tdDomaine = document.createElement('td');
            const bgColor = allColors.background[domainIndex] || 'rgba(128, 128, 128, 0.8)';

            tdDomaine.innerHTML = `
                <span class="color-box" style="background-color: ${bgColor}; width: 12px; height: 12px; display: inline-block; margin-right: 5px;"></span>
                <span class="domain-name" style="font-size: 11px;">${domaine}</span>
            `;
            tdDomaine.style.position = 'sticky';
            tdDomaine.style.left = '0';
            tdDomaine.style.backgroundColor = '#f8f9fa';
            tdDomaine.style.zIndex = '5';
            tdDomaine.style.minWidth = '100px';
            tr.appendChild(tdDomaine);

            eventCategories.forEach(category => {
                const item = rawData2.find(d => {
                    const dCategoryName = (d.CodeCategorieName && d.CodeCategorieName !== '') ? d.CodeCategorieName : 'Non Spécifié';
                    const dDomaineName = (d.DomaineName && d.DomaineName !== '') ? d.DomaineName : 'Non Spécifié';
                    return dCategoryName === category && dDomaineName === domaine;
                });
                const count = item ? item.Count : 0;
                const totalForCategory = categoryTotals[category];
                const percentage = totalForCategory > 0 ? (count / totalForCategory * 100) : 0;

                let tdPercentage = document.createElement('td');
                tdPercentage.textContent = `${percentage.toFixed(1)}%`;
                tdPercentage.style.textAlign = 'center';
                tdPercentage.style.fontSize = '11px';
                tdPercentage.style.padding = '4px';
                tr.appendChild(tdPercentage);
            });

            legendTableBody.appendChild(tr);
        });


        legendTableWrapper.style.overflowX = 'auto';
        legendTableWrapper.style.maxWidth = '100%';


        const table = legendTableWrapper.querySelector('table');
        if (table) {
            table.style.width = '100%';
            table.style.borderCollapse = 'collapse';
            table.style.fontSize = '11px';
            table.style.tableLayout = 'auto'; 
        }

        legendTableWrapper.classList.remove('hidden');

    } catch (error) {
        console.error("Erreur lors de la génération du tableau de bord:", error);
        console.error("Stack trace:", error.stack);
        errorMessageElement.textContent = `Impossible de charger les données du tableau de bord : ${error.message}. Veuillez réessayer.`;
        errorMessageElement.classList.remove('hidden');
    } finally {
        loadingElement.classList.add('hidden');
    }
});