/* ==========================================================
   Customer Service Performance Monitoring System
   Management dashboard: live clock and Chart.js visualizations
   ========================================================== */

(function () {
    "use strict";

    // ------------------------------------------------------
    // Live browser clock (no server requests)
    // ------------------------------------------------------

    const dateElement = document.getElementById("liveDate");
    const timeElement = document.getElementById("liveTime");

    const monthNames = [
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December"
    ];

    function pad2(value) {
        return String(value).padStart(2, "0");
    }

    function updateClock() {
        const now = new Date();

        if (dateElement) {
            dateElement.textContent =
                pad2(now.getDate()) + " " +
                monthNames[now.getMonth()] + " " +
                now.getFullYear();
        }

        if (timeElement) {
            let hours = now.getHours();
            const meridiem = hours >= 12 ? "PM" : "AM";

            hours = hours % 12 || 12;

            timeElement.textContent =
                pad2(hours) + ":" +
                pad2(now.getMinutes()) + ":" +
                pad2(now.getSeconds()) + " " +
                meridiem;
        }
    }

    updateClock();
    window.setInterval(updateClock, 1000);

    // ------------------------------------------------------
    // Chart setup
    // ------------------------------------------------------

    const source = document.getElementById("dashboardChartData");
    const ChartLib = window.Chart;

    if (!source || !ChartLib) {
        return;
    }

    let dashboardData;

    try {
        dashboardData = JSON.parse(source.textContent);
    } catch (error) {
        console.error("Dashboard chart data could not be parsed.", error);
        return;
    }

    function toNumber(value) {
        const parsed = Number(value);
        return Number.isFinite(parsed) ? parsed : 0;
    }

    function formatNumber(value, decimals) {
        return new Intl.NumberFormat(undefined, {
            minimumFractionDigits: 0,
            maximumFractionDigits: decimals
        }).format(toNumber(value));
    }

    ChartLib.defaults.font.family =
        "'Segoe UI', system-ui, -apple-system, sans-serif";
    ChartLib.defaults.font.size = 11;
    ChartLib.defaults.color = "#64748b";
    ChartLib.defaults.borderColor = "#e2e8f0";
    ChartLib.defaults.animation = false;
    ChartLib.defaults.responsive = true;
    ChartLib.defaults.maintainAspectRatio = false;

    const centerTextPlugin = {
        id: "centerText",
        afterDraw(chart, args, options) {
            if (!options || !options.text) {
                return;
            }

            const { ctx, chartArea } = chart;

            if (!ctx || !chartArea) {
                return;
            }

            const x = (chartArea.left + chartArea.right) / 2;
            const y = (chartArea.top + chartArea.bottom) / 2;

            ctx.save();
            ctx.textAlign = "center";
            ctx.textBaseline = "middle";
            ctx.fillStyle = "#1e293b";
            ctx.font = "700 24px 'Segoe UI', system-ui, sans-serif";
            ctx.fillText(options.text, x, y - 7);

            if (options.subtext) {
                ctx.fillStyle = "#64748b";
                ctx.font = "600 10px 'Segoe UI', system-ui, sans-serif";
                ctx.fillText(options.subtext, x, y + 15);
            }

            ctx.restore();
        }
    };

    const barValueLabelsPlugin = {
        id: "barValueLabels",
        afterDatasetsDraw(chart, args, options) {
            const suffix = options.suffix || "";
            const decimals = Number.isInteger(options.decimals)
                ? options.decimals
                : 2;

            const { ctx } = chart;

            if (!ctx) {
                return;
            }

            ctx.save();
            ctx.font = "600 11px 'Segoe UI', system-ui, sans-serif";
            ctx.fillStyle = "#475569";
            ctx.textAlign = "center";
            ctx.textBaseline = "bottom";

            chart.data.datasets.forEach((dataset, datasetIndex) => {
                const metadata = chart.getDatasetMeta(datasetIndex);

                if (metadata.hidden) {
                    return;
                }

                metadata.data.forEach((element, index) => {
                    const raw = dataset.data[index];

                    if (raw === null || raw === undefined) {
                        return;
                    }

                    ctx.fillText(
                        formatNumber(raw, decimals) + suffix,
                        element.x,
                        element.y - 5);
                });
            });

            ctx.restore();
        }
    };

    function doughnutLegendLabels(chart) {
        const dataset = chart.data.datasets[0];
        const total = dataset.data.reduce(
            (sum, value) => sum + toNumber(value),
            0);

        return chart.data.labels.map((label, index) => {
            const value = toNumber(dataset.data[index]);
            const percentage = total > 0 ? value / total * 100 : 0;
            const fill = dataset.backgroundColor[index];

            return {
                text: label + "  " +
                    formatNumber(value, 0) +
                    " (" + percentage.toFixed(1) + "%)",
                fillStyle: fill,
                strokeStyle: fill,
                lineWidth: 0,
                hidden: !chart.getDataVisibility(index),
                index: index
            };
        });
    }

    // Chart A: service request distribution.
    const requestCanvas = document.getElementById("requestStatusChart");
    const requestValues = dashboardData.requestStatusValues || [];
    const requestTotal = requestValues.reduce(
        (sum, value) => sum + toNumber(value),
        0);

    if (requestCanvas && requestTotal > 0) {
        new ChartLib(requestCanvas, {
            type: "doughnut",
            data: {
                labels: dashboardData.requestStatusLabels || [],
                datasets: [{
                    data: requestValues,
                    backgroundColor: ["#16a34a", "#d97706"],
                    borderColor: "#ffffff",
                    borderWidth: 2,
                    hoverOffset: 4
                }]
            },
            options: {
                cutout: "64%",
                layout: {
                    padding: 4
                },
                plugins: {
                    legend: {
                        position: "bottom",
                        labels: {
                            usePointStyle: true,
                            pointStyle: "circle",
                            boxWidth: 8,
                            boxHeight: 8,
                            padding: 14,
                            font: {
                                size: 11
                            },
                            generateLabels: doughnutLegendLabels
                        }
                    },
                    tooltip: {
                        backgroundColor: "#0f172a",
                        titleColor: "#ffffff",
                        bodyColor: "#e2e8f0",
                        padding: 10,
                        cornerRadius: 8,
                        callbacks: {
                            label(context) {
                                const value = toNumber(context.raw);
                                const total = context.dataset.data.reduce(
                                    (sum, item) => sum + toNumber(item),
                                    0);
                                const percentage = total > 0
                                    ? value / total * 100
                                    : 0;

                                return " " + context.label + ": " +
                                    formatNumber(value, 0) +
                                    " (" + percentage.toFixed(1) + "%)";
                            }
                        }
                    },
                    centerText: {
                        text: formatNumber(requestTotal, 0),
                        subtext: "TOTAL REQUESTS"
                    }
                }
            },
            plugins: [centerTextPlugin]
        });
    }

    // Chart B: productive hours versus downtime hours.
    const operationalCanvas =
        document.getElementById("operationalStatsChart");

    if (operationalCanvas) {
        new ChartLib(operationalCanvas, {
            type: "bar",
            data: {
                labels: dashboardData.operationalLabels || [],
                datasets: [{
                    label: "Hours",
                    data: dashboardData.operationalValues || [],
                    backgroundColor: ["#2563eb", "#dc2626"],
                    borderRadius: 6,
                    borderSkipped: false,
                    maxBarThickness: 90
                }]
            },
            options: {
                layout: {
                    padding: {
                        top: 24
                    }
                },
                plugins: {
                    legend: {
                        display: false
                    },
                    barValueLabels: {
                        suffix: " h",
                        decimals: 2
                    },
                    tooltip: {
                        backgroundColor: "#0f172a",
                        titleColor: "#ffffff",
                        bodyColor: "#e2e8f0",
                        padding: 10,
                        cornerRadius: 8,
                        callbacks: {
                            label(context) {
                                return " " + context.label + ": " +
                                    formatNumber(context.raw, 2) + " h";
                            }
                        }
                    }
                },
                scales: {
                    x: {
                        grid: {
                            display: false
                        },
                        border: {
                            display: false
                        },
                        ticks: {
                            color: "#475569",
                            font: {
                                size: 11,
                                weight: "600"
                            }
                        }
                    },
                    y: {
                        beginAtZero: true,
                        border: {
                            display: false
                        },
                        grid: {
                            color: "#eef2f7"
                        },
                        title: {
                            display: true,
                            text: "Hours",
                            color: "#64748b",
                            font: {
                                size: 10,
                                weight: "600"
                            }
                        },
                        ticks: {
                            callback(value) {
                                return formatNumber(value, 0) + " h";
                            }
                        }
                    }
                }
            },
            plugins: [barValueLabelsPlugin]
        });
    }
})();
