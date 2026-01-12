
Chart.register(ChartDataLabels);

function getPieChartColors(labels) {
    const predefinedColors = [
        { background: 'rgba(255, 99, 132, 0.8)', border: 'rgb(255, 99, 132)' },  
        { background: 'rgba(255, 206, 86, 0.8)', border: 'rgb(255, 206, 86)' }, 
        { background: 'rgba(75, 192, 192, 0.8)', border: 'rgb(75, 192, 192)' },
        { background: 'rgba(153, 102, 255, 0.8)', border: 'rgb(153, 102, 255)' }, 
        { background: 'rgba(255, 159, 64, 0.8)', border: 'rgb(255, 159, 64)' }, 
        { background: 'rgba(54, 162, 235, 0.8)', border: 'rgb(54, 162, 235)' }  
    ];

    
    const statusColorMap = new Map([
        ['OPEN', predefinedColors[0]], 
        ['PENDING', predefinedColors[1]], 
        ['CLOSED', predefinedColors[2]], 
        ['REOPENED', predefinedColors[3]], 
        ['Non Spécifié', predefinedColors[4]] 
    ]);

    const backgroundColors = [];
    const borderColors = [];
    let colorIndex = 0;

    labels.forEach(label => {
        let colors;

        if (statusColorMap.has(label)) {
            colors = statusColorMap.get(label);
        } else {
            colors = predefinedColors[colorIndex % predefinedColors.length];
            colorIndex++;
        }

        if (colors && colors.background && colors.border) {
            backgroundColors.push(colors.background);
            borderColors.push(colors.border);
        } else {
   
            console.warn(`Couleur de fallback utilisée pour: ${label}`);
            backgroundColors.push('rgba(128, 128, 128, 0.8)');
            borderColors.push('rgb(128, 128, 128)');
        }
    });

    return { background: backgroundColors, border: borderColors };
}

function getSimplePieColors(labelCount) {
    const simpleColors = {
        background: [
            'rgba(255, 99, 132, 0.8)', 
            'rgba(255, 206, 86, 0.8)', 
            'rgba(75, 192, 192, 0.8)', 
            'rgba(153, 102, 255, 0.8)',
            'rgba(255, 159, 64, 0.8)', 
            'rgba(54, 162, 235, 0.8)'  
        ],
        border: [
            'rgb(255, 99, 132)',
            'rgb(255, 206, 86)',
            'rgb(75, 192, 192)',
            'rgb(153, 102, 255)',
            'rgb(255, 159, 64)',
            'rgb(54, 162, 235)'
        ]
    };

    const backgroundColors = [];
    const borderColors = [];

    for (let i = 0; i < labelCount; i++) {
        backgroundColors.push(simpleColors.background[i % simpleColors.background.length]);
        borderColors.push(simpleColors.border[i % simpleColors.border.length]);
    }

    return { background: backgroundColors, border: borderColors };
}

document.addEventListener('DOMContentLoaded', () => {
    const loadingElement = document.getElementById('loading-chart-8');
    const errorMessageElement = document.getElementById('error-message-chart-8');
    const chartContainer = document.querySelector('#chart-container-8');
    chartContainer.style.display = 'none';

    loadingElement.classList.remove('hidden');
    errorMessageElement.classList.add('hidden');

    try {
        if (!rawData8 || rawData8.length === 0) {
            errorMessageElement.textContent = 'Aucune donnée disponible pour les statuts d\'événements.';
            errorMessageElement.classList.remove('hidden');
            return;
        }

        console.log('rawData8:', rawData8);

        const statutTotals = {};
        let grandTotalReports = 0;

        rawData8.forEach(item => {
            const statut = item.StatutName || 'Non Spécifié';
            statutTotals[statut] = (statutTotals[statut] || 0) + item.Count;
            grandTotalReports += item.Count;
        });

        const labels = Object.keys(statutTotals).sort((a, b) => {
            const order = ['OPEN', 'PENDING', 'CLOSED', 'REOPENED', 'Non Spécifié'];
            return order.indexOf(a) - order.indexOf(b);
        });

        const data = labels.map(label => statutTotals[label]);
        const percentages = labels.map(label => {
            return grandTotalReports > 0 ? (statutTotals[label] / grandTotalReports * 100) : 0;
        });

        console.log('Labels:', labels); 
        console.log('Data:', data);


        const pieChartColors = getSimplePieColors(labels.length);

        console.log('Colors:', pieChartColors); 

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
                borderWidth: 2,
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
                    display: function (context) {
                        return percentages[context.dataIndex] > 3;
                    }
                }
            }]
        };

        const ctx = document.getElementById('statutEvenementsPieChart-8').getContext('2d');
        new Chart(ctx, {
            type: 'pie',
            data: chartData,
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    title: { display: false },
                    legend: {
                        display: true,
                        position: 'bottom',
                        labels: {
                            boxWidth: 20,
                            padding: 15,
                            color: '#333',
                            font: { size: 12 }
                        }
                    },
                    tooltip: {
                        callbacks: {
                            label: function (context) {
                                let label = context.label || '';
                                if (label) label += ': ';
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
        console.error("Stack trace:", error.stack);
        errorMessageElement.textContent = `Impossible de charger les données du graphique : ${error.message}. Veuillez réessayer.`;
        errorMessageElement.classList.remove('hidden');
    } finally {
        loadingElement.classList.add('hidden');
    }
});