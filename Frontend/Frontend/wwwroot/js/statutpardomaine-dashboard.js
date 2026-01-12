
Chart.register(ChartDataLabels);

function getStatutColors() {
    return {
        'OPEN': { background: 'rgba(255, 99, 132, 0.8)', border: 'rgb(255, 99, 132)' },  
        'PENDING': { background: 'rgba(255, 206, 86, 0.8)', border: 'rgb(255, 206, 86)' }, 
        'CLOSED': { background: 'rgba(75, 192, 192, 0.8)', border: 'rgb(75, 192, 192)' }, 
        'REOPENED': { background: 'rgba(255, 0, 0, 0.8)', border: 'rgb(255, 0, 0)' }    
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const loadingElement = document.getElementById('loading-chart-9');
    const errorMessageElement = document.getElementById('error-message-chart-9');
    const chartContainer = document.querySelector('#chart-container-9');
    const legendTableWrapper = document.getElementById('legend-table-wrapper-9');
    const legendTableHead = document.getElementById('legend-table-head-9');
    const legendTableBody = document.getElementById('legend-table-body-9');

    chartContainer.style.display = 'none'; 
    legendTableWrapper.classList.add('hidden'); 

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');

    try {
 
        if (!rawData9 || rawData9.length === 0) {
            errorMessageElement.textContent = 'aucune donnée disponible pour le statut par domaine.';
            errorMessageElement.classList.remove('hidden');
            return;
        }

        const domains = [...new Set(rawData9.map(d => d.DomaineName))].sort(); 
        const statutCategories = [...new Set(rawData9.map(d => d.StatutName))].sort((a, b) => {
            
            const order = ['OPEN', 'PENDING', 'CLOSED', 'REOPENED', 'Non Spécifié'];
            return order.indexOf(a) - order.indexOf(b);
        });


        const domainTotals = {}; 
        rawData9.forEach(item => {
            const domain = item.DomaineName || 'Non Spécifié';
            domainTotals[domain] = (domainTotals[domain] || 0) + item.Count;
        });

        const datasets = [];
        const statutColorMap = getStatutColors();

        statutCategories.forEach(category => {
            const colors = statutColorMap[category];
            if (!colors) {
                console.warn(`Color not defined for status category: ${category}`);
                return; 
            }

            const dataForCategory = domains.map(domain => {
                const item = rawData9.find(d => d.StatutName === category && d.DomaineName === domain);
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
                stack: 'StatutPercentages', 
                datalabels: { 
                    formatter: function(value, context) {
                        return value > 0.0 && value !== 100.0 ? value.toFixed(1) + '%' : ''; 
                    },
                    color: '#000', 
                    font: {
                        weight: 'bold',
                        size: 9
                    },
                    anchor: 'center', 
                    align: 'center',
                    display: function(context) { 
                        const dataValue = context.dataset.data[context.dataIndex];
                        const hasOtherSegments = context.chart.data.datasets.some(ds => ds !== context.dataset && ds.data[context.dataIndex] > 0);
                        return dataValue > 3 || (dataValue === 100 && !hasOtherSegments);
                    }
                }
            });
        });

        const ctx = document.getElementById('statutEvenementsStacked100Chart-9').getContext('2d');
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
                            label: function(context) {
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
                            callback: function(value) {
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
        let thStatut = document.createElement('th');
        thStatut.textContent = 'STATUT';
        headerRow.appendChild(thStatut);

        domains.forEach(domain => {
            let thDomain = document.createElement('th');
            thDomain.textContent = domain;
            headerRow.appendChild(thDomain);
        });
        legendTableHead.appendChild(headerRow);


        statutCategories.forEach((category, categoryIndex) => {
            let tr = document.createElement('tr');
            
            let tdCategory = document.createElement('td');
            const categoryColors = statutColorMap[category];
            const colorStyle = categoryColors ? `background-color: ${categoryColors.background.replace(', 0.8)', ')')};` : '';
            tdCategory.innerHTML = `
                <span class="color-box" style="${colorStyle}"></span>
                <span class="domain-name">${category}</span>
            `;
            tr.appendChild(tdCategory);

            domains.forEach(domain => {
                const item = rawData9.find(d => d.StatutName === category && d.DomaineName === domain);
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
        console.error("Error generating dashboard:", error);
        errorMessageElement.textContent = `Could not load dashboard data: ${error.message}. Please try again.`;
        errorMessageElement.classList.remove('hidden');
    } finally {
        loadingElement.classList.add('hidden');
    }
});