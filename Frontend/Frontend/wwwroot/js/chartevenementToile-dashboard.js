document.addEventListener('DOMContentLoaded', () => {
    const loadingElement = document.getElementById('loading-chart-3');
    const errorMessageElement = document.getElementById('error-message-chart-3');
    const chartContainer = document.querySelector('#chart-container-3');
    chartContainer.style.display = 'none';

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');

    console.log('rawData3:', rawData3);
    try {
        if (!rawData3 || rawData3.length === 0) {
            errorMessageElement.textContent = 'Aucune donnée disponible pour les événements de sécurité.';
            errorMessageElement.classList.remove('hidden');
            return;
        }

        const categoryTotals = {};
        let grandTotalReports = 0;

        rawData3.forEach(item => {
            const category = (item.CodeCategorieName && item.CodeCategorieName !== '') ? item.CodeCategorieName : 'Non Spécifié';
            categoryTotals[category] = (categoryTotals[category] || 0) + item.Count;
            grandTotalReports += item.Count;
        });

        const labels = Object.keys(categoryTotals).sort((a, b) => a.localeCompare(b));
        const percentages = labels.map(label => {
            return grandTotalReports > 0 ? (categoryTotals[label] / grandTotalReports * 100) : 0;
        });

        const maxPercentage = Math.max(...percentages, 0);

        let dynamicMax = 0;
        if (maxPercentage > 0) {
            dynamicMax = Math.ceil(maxPercentage / 10) * 10;
            if (dynamicMax < maxPercentage) {
                dynamicMax += 10;
            }
        }
        if (dynamicMax === 0 && maxPercentage === 0) {
            dynamicMax = 10;
        }

        const chartData = {
            labels: labels,
            datasets: [{
                label: '% du total global',
                data: percentages,
                backgroundColor: 'rgba(255, 99, 132, 0.2)',
                borderColor: 'rgb(255, 99, 132)',
                borderWidth: 1, 
                pointBackgroundColor: 'rgb(54, 162, 235)',
                pointBorderColor: '#fff',
                pointBorderWidth: 1, 
                pointRadius: 3, 
                pointHoverBackgroundColor: '#fff',
                pointHoverBorderColor: 'rgb(54, 162, 235)',
                pointHoverBorderWidth: 2,
                pointHoverRadius: 5
            }]
        };

        const ctx = document.getElementById('evenementsSecuriteRadarChart-3').getContext('2d');
        new Chart(ctx, {
            type: 'radar',
            data: chartData,
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    title: {
                        display: false,
                    },
                    legend: {
                        display: true,
                        position: 'bottom',
                        labels: {
                            color: '#555'
                        }
                    },
                    tooltip: {
                        callbacks: {
                            label: function (context) {
                                let label = context.dataset.label || '';
                                if (label) {
                                    label += ': ';
                                }
                                if (context.parsed.r !== null) {
                                    label += context.parsed.r.toFixed(1) + '%';
                                }
                                return label;
                            }
                        }
                    }, datalabels: {
                        display: false
                    }
                },
                scales: {
                    r: {
                        angleLines: {
                            color: '#d1d5db',
                        },
                        grid: {
                            color: '#e5e7eb',
                        },
                        pointLabels: {
                            color: '#4b5563',
                            font: {
                                size: 12,
                            }
                        },
                        suggestedMin: 0,
                        max: dynamicMax,
                        ticks: {
                            beginAtZero: true,
                            backdropColor: 'rgba(255, 255, 255, 0.75)',
                            color: '#6b7280',
                            font: {
                                size: 1,
                            },
                            callback: function (value) {
                                return value.toFixed(0) + '%';
                            }
                        }
                    }
                }
            }
        });

        chartContainer.style.display = 'block';

    } catch (error) {
        console.error("Erreur lors de la génération du graphique radar:", error);
        errorMessageElement.textContent = `Impossible de charger les données du graphique : ${error.message}. Veuillez réessayer.`;
        errorMessageElement.classList.remove('hidden');
    } finally {
        loadingElement.classList.add('hidden');
    }
});