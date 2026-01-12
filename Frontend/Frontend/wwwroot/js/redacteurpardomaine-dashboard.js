
Chart.register(ChartDataLabels);


function getRedacteurColors(numColors) {
    const colors = [
        'rgb(54, 162, 235)',  
        'rgb(255, 99, 132)', 
        'rgb(255, 206, 86)',  
        'rgb(75, 192, 192)',  
        'rgb(153, 102, 255)', 
        'rgb(255, 159, 64)',  
        'rgb(199, 199, 199)'  
    ];
    const backgroundColors = colors.map(color => color.replace('rgb', 'rgba').replace(')', ', 0.8)'));
    const borderColors = colors.map(color => color.replace('rgb', 'rgba').replace(')', ', 1)'));

    return { background: backgroundColors.slice(0, numColors), border: borderColors.slice(0, numColors) };
}

document.addEventListener('DOMContentLoaded', () => {
    const loadingElement = document.getElementById('loading-chart-7');
    const errorMessageElement = document.getElementById('error-message-chart-7');
    const chartContainer = document.querySelector('#chart-container-7');
    const legendTableWrapper = document.getElementById('legend-table-wrapper-7');
    const legendTableHead = document.getElementById('legend-table-head-7');
    const legendTableBody = document.getElementById('legend-table-body-7');

    chartContainer.style.display = 'none'; 
    legendTableWrapper.classList.add('hidden'); 

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');

    try {
        if (!rawData7 || rawData7.length === 0) {
            errorMessageElement.textContent = 'Aucune donnée disponible pour ce tableau de bord.';
            errorMessageElement.classList.remove('hidden');
            return;
        }

        const domains = [...new Set(rawData7.map(d => d.DomaineName))].sort();
        const redacteurCategories = [...new Set(rawData7.map(d => d.RedacteurName))].sort(); 

        const domainTotals = {}; 
        rawData7.forEach(item => {
            const domain = item.DomaineName || 'Non Spécifié';
            domainTotals[domain] = (domainTotals[domain] || 0) + item.Count;
        });

        const datasets = [];
        const allColors = getRedacteurColors(redacteurCategories.length); 

        redacteurCategories.forEach((category, index) => {
            const dataForCategory = domains.map(domain => {
                const item = rawData7.find(d => d.RedacteurName === category && d.DomaineName === domain);
                const count = item ? item.Count : 0;
                const totalForDomain = domainTotals[domain]; 
                return totalForDomain > 0 ? (count / totalForDomain * 100) : 0;
            });

            datasets.push({
                label: category,
                data: dataForCategory,
                backgroundColor: allColors.background[index % allColors.background.length],
                borderColor: allColors.border[index % allColors.border.length],
                borderWidth: 1,
                stack: 'RedacteurPercentages', 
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

        const ctx = document.getElementById('redacteursStacked100Chart-7').getContext('2d');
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
        let thRedacteur = document.createElement('th');
        thRedacteur.textContent = 'RÉDACTEUR';
        headerRow.appendChild(thRedacteur);

        domains.forEach(domain => {
            let thDomain = document.createElement('th');
            thDomain.textContent = domain;
            headerRow.appendChild(thDomain);
        });
        legendTableHead.appendChild(headerRow);

       
        redacteurCategories.forEach((category, categoryIndex) => {
            let tr = document.createElement('tr');
            
            let tdCategory = document.createElement('td');
            const categoryColors = allColors.background[categoryIndex % allColors.background.length];
            const colorStyle = `background-color: ${categoryColors.replace(', 0.8)', ')')};`; 
            tdCategory.innerHTML = `
                <span class="color-box" style="${colorStyle}"></span>
                <span class="domain-name">${category}</span>
            `;
            tr.appendChild(tdCategory);

            domains.forEach(domain => {
                const item = rawData7.find(d => d.RedacteurName === category && d.DomaineName === domain);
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