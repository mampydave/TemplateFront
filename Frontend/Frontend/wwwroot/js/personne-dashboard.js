
Chart.register(ChartDataLabels);

function getSeriesColors() {
    return {
        'Nb': { background: 'rgba(54, 162, 235, 0.8)', border: 'rgb(54, 162, 235)' } 
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const loadingElement = document.getElementById('loading-chart-5');
    const errorMessageElement = document.getElementById('error-message-chart-5');
    const chartContainer = document.querySelector('#chart-container-5');
    const legendTableWrapper = document.getElementById('legend-table-wrapper-5');
    const legendTableHead = document.getElementById('legend-table-head-5');
    const legendTableBody = document.getElementById('legend-table-body-5');

    chartContainer.style.display = 'none'; 
    legendTableWrapper.classList.add('hidden');

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');
    console.log('rawData5:', rawData5);
    try {
        if (!rawData5 || rawData5.length === 0) {
            errorMessageElement.textContent = 'Aucune donnée disponible pour les personnes concernées.';
            errorMessageElement.classList.remove('hidden');
            return;
        }

    
        rawData5.sort((a, b) => a.PersonneName.localeCompare(b.PersonneName));

        const PersonneNames = rawData5.map(d => d.PersonneName);
        const grandTotalReports = rawData5.reduce((sum, item) => sum + item.Count, 0);

 
        const serie1Percentages = rawData5.map(d => 
            grandTotalReports > 0 ? (d.Count / grandTotalReports * 100) : 0
        );

        const colors = getSeriesColors();

        const maxPercentage = Math.max(...serie1Percentages, 0);
        let dynamicMax = 10;
        if (maxPercentage > 0) {
            dynamicMax = Math.ceil(maxPercentage / 10) * 10;
        }
     
        dynamicMax = Math.max(dynamicMax, 10);

        const datasets = [
            {
                label: 'Nb',
                data: serie1Percentages,
                backgroundColor: colors['Nb'].background,
                borderColor: colors['Nb'].border,
                borderWidth: 1,
                datalabels: {
                    formatter: function(value) {
                        return value > 0 ? value.toFixed(1) + '%' : ''; 
                    },
                    color: '#000',
                    font: {
                        weight: 'bold',
                        size: 9
                    },
                    anchor: 'end',
                    align: 'top'
                }
            }
        ];

  
        const ctx = document.getElementById('personnesConcerneesBarChart-5').getContext('2d');
        new Chart(ctx, {
            type: 'bar', 
            data: {
                labels: PersonneNames, 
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
                        stacked: false, 
                        title: {
                            display: false,
                            text: 'Personne'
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
                        beginAtZero: true,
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
                        max: dynamicMax,
                        ticks: {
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

        let headerRow1 = document.createElement('tr');
        headerRow1.innerHTML = `<th></th>` + 
                               PersonneNames.map(name => `<th>${name}</th>`).join('');
        legendTableHead.appendChild(headerRow1);

    
        let trSerie1 = document.createElement('tr');
        let tdLabelSerie1 = document.createElement('td');
        const colorProps = colors['Nb'];
        const colorStyle = colorProps ? `background-color: ${colorProps.border};` : '';
        tdLabelSerie1.innerHTML = `
            <span class="color-box" style="${colorStyle}"></span>
            <span class="series-label">Nb</span>
        `;
        trSerie1.appendChild(tdLabelSerie1);

        serie1Percentages.forEach(percentage => {
            let tdValue = document.createElement('td');
            tdValue.textContent = `${percentage.toFixed(1)}%`;
            trSerie1.appendChild(tdValue);
        });
        legendTableBody.appendChild(trSerie1);

        legendTableWrapper.classList.remove('hidden'); 

    } catch (error) {
        console.error("Erreur lors de la génération du tableau de bord:", error);
        errorMessageElement.textContent = `Impossible de charger les données du tableau de bord : ${error.message}. Veuillez réessayer.`;
        errorMessageElement.classList.remove('hidden');
    } finally {
        loadingElement.classList.add('hidden');
    }
});