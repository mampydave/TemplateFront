Chart.register(ChartDataLabels);


function getPieChartColors(numColors) {
    const colors = [
        'rgb(255, 99, 132)',  
        'rgb(255, 159, 64)',  
        'rgb(255, 206, 86)', 
        'rgb(54, 162, 235)', 
        'rgb(75, 192, 192)',  
        'rgb(153, 102, 255)', 
        'rgb(199, 199, 199)' 
    ];
    const backgroundColors = colors.map(color => color.replace('rgb', 'rgba').replace(')', ', 0.8)'));
    const borderColors = colors.map(color => color.replace('rgb', 'rgba').replace(')', ', 1)'));

    return { background: backgroundColors.slice(0, numColors), border: borderColors.slice(0, numColors) };
}

document.addEventListener('DOMContentLoaded', () => {
    const loadingElement = document.getElementById('loading-chart-10');
    const errorMessageElement = document.getElementById('error-message-chart-10');
    const chartContainer = document.querySelector('#chart-container-10');
    chartContainer.style.display = 'none'; 

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');

    try {
        if (!rawData10 || rawData10.length === 0) {
            errorMessageElement.textContent = 'Aucune donnée disponible pour les types d\'événements.';
            errorMessageElement.classList.remove('hidden');
            return;
        }

        const typeEvenementTotals = {};
        let grandTotalReports = 0;

        rawData10.forEach(item => {
            const typeEvenement = item.TypeEvenementName || 'Non Spécifié';
            typeEvenementTotals[typeEvenement] = (typeEvenementTotals[typeEvenement] || 0) + item.Count;
            grandTotalReports += item.Count;
        });

        const labels = Object.keys(typeEvenementTotals).sort((a, b) => {
          
            const order = ['Accident', 'Incident grave', 'Incident', 'Autre', 'Non Spécifié'];
            return order.indexOf(a) - order.indexOf(b);
        });
        
        const data = labels.map(label => typeEvenementTotals[label]);
        const percentages = labels.map(label => {
            return grandTotalReports > 0 ? (typeEvenementTotals[label] / grandTotalReports * 100) : 0;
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

        const ctx = document.getElementById('typeEvenementsSecuritePieChart-10').getContext('2d');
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