(() => {
    const dataElement = document.getElementById("dashboard-data");
    if (!(dataElement instanceof HTMLScriptElement)) {
        throw new Error("No se encontró la configuración de datos del dashboard.");
    }

    const data = JSON.parse(dataElement.textContent || "");
    Chart.defaults.color = "#d1d5db";
    Chart.defaults.borderColor = "rgba(255, 255, 255, 0.12)";
    Chart.defaults.locale = document.documentElement.lang;

    const crearGrafico = (id, configuracion) => {
        const canvas = document.getElementById(id);
        if (!(canvas instanceof HTMLCanvasElement)) {
            throw new Error(`No se encontró el elemento del gráfico: ${id}.`);
        }

        return new Chart(canvas, configuracion);
    };

    if (data.productos.length > 0) {
        crearGrafico("top-products-chart", {
            type: "bar",
            data: {
                labels: data.productos.map((producto) => producto.nombre),
                datasets: [{
                    label: data.etiquetaUnidades,
                    data: data.productos.map((producto) => producto.cantidad),
                    backgroundColor: "rgba(13, 202, 240, 0.65)",
                    borderColor: "#0dcaf0",
                    borderWidth: 1,
                    borderRadius: 6
                }]
            },
            options: {
                maintainAspectRatio: false,
                responsive: true,
                plugins: {
                    legend: { display: false }
                },
                scales: {
                    x: { grid: { display: false } },
                    y: {
                        beginAtZero: true,
                        title: { display: true, text: data.etiquetaUnidades }
                    }
                }
            }
        });
    }

    const cantidadReservas = data.reservas.reduce(
        (total, estado) => total + estado.cantidad,
        0);

    if (cantidadReservas > 0) {
        crearGrafico("reservations-status-chart", {
            type: "doughnut",
            data: {
                labels: data.reservas.map((estado) => estado.nombre),
                datasets: [{
                    label: data.etiquetaReservas,
                    data: data.reservas.map((estado) => estado.cantidad),
                    backgroundColor: data.reservas.map((estado) => estado.color),
                    borderColor: "#212529",
                    borderWidth: 2
                }]
            },
            options: {
                maintainAspectRatio: false,
                responsive: true,
                plugins: {
                    legend: { position: "bottom" }
                }
            }
        });
    }
})();
