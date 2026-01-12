
Chart.register(ChartDataLabels);


function getPieChartColors(numColors) {
    const colors = [
        'rgb(54, 162, 235)',  // Bleu
        'rgb(255, 99, 132)',  // Rouge
        'rgb(255, 206, 86)',  // Jaune
        'rgb(75, 192, 192)',  // Vert
        'rgb(153, 102, 255)', // Violet
        'rgb(255, 159, 64)',  // Orange
        'rgb(199, 199, 199)'  // Gris
    ];
    const backgroundColors = colors.map(color => color.replace('rgb', 'rgba').replace(')', ', 0.8)'));
    const borderColors = colors.map(color => color.replace('rgb', 'rgba').replace(')', ', 1)'));

    return { background: backgroundColors.slice(0, numColors), border: borderColors.slice(0, numColors) };
}

document.addEventListener('DOMContentLoaded', () => {
    const loadingElement = document.getElementById('loading-chart-6');
    const errorMessageElement = document.getElementById('error-message-chart-6');
    const chartContainer = document.querySelector('#chart-container-6');
    chartContainer.style.display = 'none'; 

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');

    try {
       
        if (!rawData6 || rawData6.length === 0) {
            errorMessageElement.textContent = 'Aucune donnée disponible pour les rédacteurs.';
            errorMessageElement.classList.remove('hidden');
            return;
        }

        const redacteurTotals = {};
        let grandTotalReports = 0;

        rawData6.forEach(item => {
            const redacteur = item.RedacteurName || 'Non Spécifié';
            redacteurTotals[redacteur] = (redacteurTotals[redacteur] || 0) + item.Count;
            grandTotalReports += item.Count;
        });

        const labels = Object.keys(redacteurTotals).sort(); 
        
        const data = labels.map(label => redacteurTotals[label]);
        const percentages = labels.map(label => {
            return grandTotalReports > 0 ? (redacteurTotals[label] / grandTotalReports * 100) : 0;
        });

        const pieChartColors = getPieChartColors(labels.length);

      
        const uniformOffset = 5; 
        let offsetArray = new Array(labels.length).fill(uniformOffset); 

        if (percentages.length > 0) {
            const maxPercentage = Math.max(...percentages);
            const indexOfMax = percentages.indexOf(maxPercentage);
            if (indexOfMax !== -1) {
              
                offsetArray[indexOfMax] = uniformOffset + 15; 
            }
        }


        const chartData = {
            labels: labels,
            datasets: [{
                data: data,
                backgroundColor: pieChartColors.background,
                borderColor: pieChartColors.border,
                borderWidth: 1,
                offset: offsetArray, 
                datalabels: {
                    formatter: (value, context) => {
                        const percentage = percentages[context.dataIndex];
                        return percentage > 0.0 ? percentage.toFixed(1) + '%' : '';
                    },
                    color: '#000',
                    font: {
                        weight: 'bold',
                        size: 12
                    },
                    anchor: 'end',
                    align: 'start', 
                    offset: 8, 
                    display: function(context) {
                        return percentages[context.dataIndex] > 3;
                    }
                }
            }]
        };

        const ctx = document.getElementById('redacteurPieChart-6').getContext('2d');
        new Chart(ctx, {
            type: 'pie', 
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
                            boxWidth: 20,
                            padding: 15,
                            color: '#333',
                            font: {
                                size: 12
                            }
                        }
                    },
                    tooltip: {
                        callbacks: {
                            label: function(context) {
                                let label = context.label || '';
                                if (label) {
                                    label += ': ';
                                }
                                const value = percentages[context.dataIndex];
                                label += value.toFixed(1) + '%';
                                return label;
                            }
                        }
                    },
                    datalabels: {} 
                }
            }
        });

        chartContainer.style.display = 'flex'; 

    } catch (error) {
        console.error("Erreur lors de la génération du graphique circulaire:", error);
        errorMessageElement.textContent = `Impossible de charger les données du graphique : ${error.message}. Veuillez réessayer.`;
        errorMessageElement.classList.remove('hidden');
    } finally {
        loadingElement.classList.add('hidden');
    }
});