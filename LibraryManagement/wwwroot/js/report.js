document.addEventListener("DOMContentLoaded", function () {
    const barChart = document.getElementById("barChart");
    const pieChart = document.getElementById("pieChart");

    if (!barChart || !pieChart || typeof reportData === "undefined") return;

    const barContext = barChart.getContext("2d");
    const barGradient = barContext.createLinearGradient(0, 0, 0, 260);
    barGradient.addColorStop(0, "rgba(45, 127, 249, 0.95)");
    barGradient.addColorStop(1, "rgba(20, 63, 122, 0.82)");

    new Chart(barChart, {
        type: "bar",
        data: {
            labels: ["Đầu sách", "Cuốn sách", "Độc giả", "Nhân viên"],
            datasets: [{
                label: "Số lượng",
                data: [
                    reportData.tongSoSach,
                    reportData.tongSoCuonSach,
                    reportData.tongSoDocGia,
                    reportData.tongSoNhanVien
                ],
                backgroundColor: barGradient,
                borderWidth: 1,
                borderRadius: 14,
                maxBarThickness: 56
            }]
        },
        options: {
            responsive: true,
            animation: {
                duration: 1200,
                easing: "easeOutQuart"
            },
            plugins: {
                legend: { display: false },
                tooltip: {
                    backgroundColor: "rgba(15, 23, 42, 0.92)",
                    padding: 12,
                    cornerRadius: 12,
                    displayColors: false
                }
            },
            scales: {
                x: {
                    grid: {
                        display: false
                    },
                    ticks: {
                        color: "#46566f",
                        font: {
                            weight: 600
                        }
                    }
                },
                y: {
                    beginAtZero: true,
                    grid: {
                        color: "rgba(148, 163, 184, 0.18)"
                    },
                    ticks: {
                        precision: 0,
                        color: "#5b6575"
                    }
                }
            }
        }
    });

    new Chart(pieChart, {
        type: "pie",
        data: {
            labels: ["Đang mượn", "Đã trả", "Quá hạn"],
            datasets: [{
                data: [
                    reportData.tongPhieuDangMuon,
                    reportData.tongPhieuDaTra,
                    reportData.tongPhieuQuaHan
                ],
                backgroundColor: ["#2f7ff7", "#28b36f", "#ff8f3d"],
                borderWidth: 0,
                hoverOffset: 10
            }]
        },
        options: {
            responsive: true,
            animation: {
                animateRotate: true,
                duration: 1300
            },
            plugins: {
                legend: {
                    position: "bottom",
                    labels: {
                        usePointStyle: true,
                        pointStyle: "circle",
                        padding: 18
                    }
                },
                tooltip: {
                    backgroundColor: "rgba(15, 23, 42, 0.92)",
                    padding: 12,
                    cornerRadius: 12
                }
            }
        }
    });
});
