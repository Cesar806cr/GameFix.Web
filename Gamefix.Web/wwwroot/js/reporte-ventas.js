(() => {
    const canvas = document.getElementById("ventas-cliente-chart");
    const dataElement = document.getElementById("ventas-cliente-data");

    if (!canvas || !dataElement || typeof Chart !== "function") {
        if (canvas) {
            canvas.parentElement.hidden = true;
        }
        return;
    }

    const data = JSON.parse(dataElement.textContent);
    const locale = document.documentElement.lang || "es-CR";
    const moneda = new Intl.NumberFormat(locale, { style: "currency", currency: "CRC" });

    new Chart(canvas, {
        type: "bar",
        data: {
            labels: data.etiquetas,
            datasets: [{
                label: data.tituloImporte,
                data: data.valores,
                backgroundColor: "rgba(13, 202, 240, 0.65)",
                borderColor: "#0dcaf0",
                borderWidth: 1,
                borderRadius: 6
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            color: "#d1d5db",
            plugins: {
                legend: { display: false },
                tooltip: {
                    callbacks: {
                        label: (context) => moneda.format(context.parsed.y)
                    }
                }
            },
            scales: {
                x: {
                    grid: { display: false },
                    ticks: { color: "#d1d5db" }
                },
                y: {
                    beginAtZero: true,
                    grid: { color: "rgba(255, 255, 255, 0.12)" },
                    ticks: {
                        color: "#d1d5db",
                        callback: (value) => moneda.format(value)
                    }
                }
            }
        }
    });
})();
