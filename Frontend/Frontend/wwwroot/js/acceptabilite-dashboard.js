
Chart.register(ChartDataLabels);

function getAcceptabiliteColors() {
    return {
        'Non-acceptable': { background: 'rgb(249, 26, 26)', border: 'rgb(255, 99, 132)' },  
        'Acceptable sous conditions': { background: 'rgb(241, 244, 37)', border: 'rgb(255, 206, 86)' },
        'Acceptable': { background: 'rgb(131, 245, 61)', border: 'rgb(75, 192, 192)' },       
        'Non Spécifié': { background: 'rgba(150, 150, 150, 0.8)', border: 'rgb(150, 150, 150)' } 
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const loadingElement = document.getElementById('loading-chart-1');
    const errorMessageElement = document.getElementById('error-message-chart-1');
    const chartContainer = document.querySelector('#chart-container-1');
    const legendTableWrapper = document.getElementById('legend-table-wrapper-1');
    const legendTableHead = document.getElementById('legend-table-head-1');
    const legendTableBody = document.getElementById('legend-table-body-1');

    chartContainer.style.display = 'none'; 
    legendTableWrapper.classList.add('hidden'); 

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');
    console.log('rawData1:', rawData1);
    try {

        if (!rawData1 || rawData1.length === 0) {
            errorMessageElement.textContent = 'Aucune donnée disponible pour ce tableau de bord.';
            errorMessageElement.classList.remove('hidden');
            return;
        }


        const allDomaineNames = rawData1.map(d => (d.DomaineName && d.DomaineName !== '') ? d.DomaineName : 'Non Spécifié');
        const allAcceptabiliteNames = rawData1.map(d => (d.AcceptabiliteName && d.AcceptabiliteName !== '') ? d.AcceptabiliteName : 'Non Spécifié');


        const domains = [...new Set(allDomaineNames)].sort();
        const acceptabiliteCategories = [...new Set(allAcceptabiliteNames)].sort((a, b) => {

            const order = ['Non-acceptable', 'Acceptable sous conditions', 'Acceptable', 'Non Spécifié'];
            const indexA = order.indexOf(a);
            const indexB = order.indexOf(b);

            return (indexA === -1 ? Infinity : indexA) - (indexB === -1 ? Infinity : indexB);
        });


        const domainTotals = {}; 
        rawData1.forEach(item => {
            const domain = (item.DomaineName && item.DomaineName !== '') ? item.DomaineName : 'Non Spécifié';
            domainTotals[domain] = (domainTotals[domain] || 0) + item.Count;
        });


        const datasets = [];
        const acceptabiliteColorMap = getAcceptabiliteColors();

        acceptabiliteCategories.forEach(category => {

            const colors = acceptabiliteColorMap[category];

            if (!colors) {
                console.warn(`Couleur non définie pour la catégorie d'acceptabilité : ${category}. Ce dataset sera ignoré.`);
                return; 
            }

            const dataForCategory = domains.map(domain => {

                const item = rawData1.find(d => {
                    const dAcceptabiliteName = (d.AcceptabiliteName && d.AcceptabiliteName !== '') ? d.AcceptabiliteName : 'Non Spécifié';
                    const dDomaineName = (d.DomaineName && d.DomaineName !== '') ? d.DomaineName : 'Non Spécifié';
                    return dAcceptabiliteName === category && dDomaineName === domain;
                });
                const count = item ? item.Count : 0;
                const totalForDomain = domainTotals[domain]; 
                return totalForDomain > 0 ? (count / totalForDomain * 100) : 0;
            });

            datasets.push({
                label: category,
                data: dataForCategory,
                backgroundColor: colors.background,
                borderColor: colors.border,
                borderWidth: 1,
                stack: 'AcceptabilitePercentages',
                datalabels: { 
                    formatter: function (value, context) {
                        return value > 0.0 && value !== 100.0 ? value.toFixed(1) + '%' : '';
                    },
                    color: '#000', 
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

        const ctx = document.getElementById('acceptabiliteStacked100Chart-1').getContext('2d');
        new Chart(ctx, {
            type: 'bar',
            data: {
                labels: domains, 
                datasets: datasets
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    title: {
                        display: false, 
                    },
                    tooltip: {
                        mode: 'index',
                        intersect: false,
                        callbacks: {
                            label: function (context) {
                                let label = context.dataset.label || '';
                                if (label) {
                                    label += ': ';
                                }
                                if (context.parsed.y !== null) {
                                    label += context.parsed.y.toFixed(1) + '%';
                                }
                                return label;
                            }
                        }
                    },
                    legend: {
                        display: false 
                    },
                    datalabels: {} 
                },
                scales: {
                    x: {
                        stacked: true, 
                        title: {
                            display: true,
                            text: 'Domaine',
                            font: {
                                size: 14,
                                weight: 'bold'
                            },
                            color: '#333'
                        },
                        ticks: {
                            color: '#666',
                            font: {
                                size: 10
                            }
                        },
                        grid: {
                            color: '#e0e0e0'
                        }
                    },
                    y: {
                        stacked: true,
                        title: {
                            display: true,
                            text: 'Pourcentage',
                            font: {
                                size: 14,
                                weight: 'bold'
                            },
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
                        grid: {
                            color: '#e0e0e0'
                        }
                    }
                }
            }
        });

        chartContainer.style.display = 'block'; 

        legendTableHead.innerHTML = '';
        legendTableBody.innerHTML = '';


        let headerRow = document.createElement('tr');
        let thAcceptabilite = document.createElement('th');
        thAcceptabilite.textContent = 'ACCEPTABILITÉ';
        headerRow.appendChild(thAcceptabilite);


        const allDomainsForTable = [...domains];

        allDomainsForTable.forEach(domain => {
            let thDomain = document.createElement('th');
            thDomain.textContent = domain;
            headerRow.appendChild(thDomain);
        });
        legendTableHead.appendChild(headerRow);


        const allAcceptabiliteCategoriesForTable = [...acceptabiliteCategories];

        allAcceptabiliteCategoriesForTable.forEach((category, categoryIndex) => {
            let tr = document.createElement('tr');

            let tdCategory = document.createElement('td');
            const categoryColors = acceptabiliteColorMap[category];
            const colorStyle = categoryColors ? `background-color: ${categoryColors.background.replace(', 0.8)', ')')};` : ''; 
            tdCategory.innerHTML = `
                <span class="color-box" style="${colorStyle}"></span>
                <span class="domain-name">${category}</span>
            `;
            tr.appendChild(tdCategory);

            allDomainsForTable.forEach(domain => {
                const item = rawData1.find(d => {
                    const dAcceptabiliteName = (d.AcceptabiliteName && d.AcceptabiliteName !== '') ? d.AcceptabiliteName : 'Non Spécifié';
                    const dDomaineName = (d.DomaineName && d.DomaineName !== '') ? d.DomaineName : 'Non Spécifié';
                    return dAcceptabiliteName === category && dDomaineName === domain;
                });
                const count = item ? item.Count : 0;
                const totalForDomain = domainTotals[domain]; 
                const percentage = totalForDomain > 0 ? (count / totalForDomain * 100) : 0;

                let tdPercentage = document.createElement('td');
                tdPercentage.textContent = `${percentage.toFixed(1)}%`;
                tr.appendChild(tdPercentage);
            });

            legendTableBody.appendChild(tr);
        });

        legendTableWrapper.classList.remove('hidden'); 

    } catch (error) {
        console.error("Erreur lors de la génération du tableau de bord:", error);
        errorMessageElement.textContent = `Impossible de charger les données du tableau de bord : ${error.message}. Veuillez réessayer.`;
        errorMessageElement.classList.remove('hidden');
    } finally {
        loadingElement.classList.add('hidden');
    }
});
