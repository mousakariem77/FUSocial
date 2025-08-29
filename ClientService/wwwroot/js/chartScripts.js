document.addEventListener("DOMContentLoaded", function () {
    // --- Biểu đồ cột: đăng ký người dùng theo tháng ---
    if (window.registrationData) {
        const ctx = document.getElementById('userRegistrationChart').getContext('2d');

        new Chart(ctx, {
            type: 'bar',
            data: {
                labels: ["Jan", "Feb", "Mar", "Apr", "May", "Jun",
                    "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
                datasets: [{
                    label: "User Registrations",
                    data: window.registrationData,
                    backgroundColor: function (context) {
                        // Gradient bar color
                        const chart = context.chart;
                        const {ctx, chartArea} = chart;

                        if (!chartArea) return null;
                        const gradient = ctx.createLinearGradient(0, chartArea.bottom, 0, chartArea.top);
                        gradient.addColorStop(0, '#3B82F6'); // blue-500
                        gradient.addColorStop(1, '#60A5FA'); // blue-400
                        return gradient;
                    },
                    borderRadius: 8,
                    barThickness: 30
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        display: false
                    },
                    tooltip: {
                        backgroundColor: '#111827', // dark tooltip
                        titleColor: '#ffffff',
                        bodyColor: '#d1d5db',
                        padding: 10,
                        borderColor: '#374151',
                        borderWidth: 1
                    }
                },
                scales: {
                    x: {
                        ticks: {
                            color: '#6B7280', // Tailwind gray-500
                            font: {
                                weight: 'bold'
                            }
                        },
                        grid: {
                            display: false
                        }
                    },
                    y: {
                        beginAtZero: true,
                        ticks: {
                            stepSize: 1,
                            precision: 0,
                            color: '#6B7280'
                        },
                        grid: {
                            color: '#E5E7EB' // Tailwind gray-200
                        }
                    }
                }
            }
        });
    }

    // --- Biểu đồ cột: bài viết theo tháng ---
    if (window.postChartData) {
        const ctx = document.getElementById('postCreatedChart').getContext('2d');

        new Chart(ctx, {
            type: 'bar',
            data: {
                labels: ["Jan", "Feb", "Mar", "Apr", "May", "Jun",
                    "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
                datasets: [{
                    label: "Monthly Posts",
                    data: window.postChartData,
                    backgroundColor: function (context) {
                        // Gradient bar color
                        const chart = context.chart;
                        const {ctx, chartArea} = chart;

                        if (!chartArea) return null;
                        const gradient = ctx.createLinearGradient(0, chartArea.bottom, 0, chartArea.top);
                        gradient.addColorStop(0, '#3B82F6'); // blue-500
                        gradient.addColorStop(1, '#60A5FA'); // blue-400
                        return gradient;
                    },
                    borderRadius: 8,
                    barThickness: 30
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        display: false
                    },
                    tooltip: {
                        backgroundColor: '#111827', // dark tooltip
                        titleColor: '#ffffff',
                        bodyColor: '#d1d5db',
                        padding: 10,
                        borderColor: '#374151',
                        borderWidth: 1
                    }
                },
                scales: {
                    x: {
                        ticks: {
                            color: '#6B7280', // Tailwind gray-500
                            font: {
                                weight: 'bold'
                            }
                        },
                        grid: {
                            display: false
                        }
                    },
                    y: {
                        beginAtZero: true,
                        ticks: {
                            stepSize: 1,
                            precision: 0,
                            color: '#6B7280'
                        },
                        grid: {
                            color: '#E5E7EB' // Tailwind gray-200
                        }
                    }
                }
            }
        });
    }


    // --- Biểu đồ tròn: tỉ lệ user login gần đây ---
    if (window.userActivityStats) {
        const active = window.userActivityStats.Active;
        const inactive = window.userActivityStats.Inactive;
        const total = active + inactive;

        const ctx = document.getElementById("userStatusChart").getContext("2d");

        new Chart(ctx, {
            type: "doughnut",
            data: {
                labels: ["Active (Last 30 days)", "Inactive"],
                datasets: [{
                    data: [active, inactive],
                    backgroundColor: ["#22c55e", "#ef4444"],
                    borderColor: "#fff",
                    borderWidth: 2,
                    hoverOffset: 12
                }]
            },
            options: {
                cutout: "80%",
                responsive: true,
                plugins: {
                    legend: {
                        position: "bottom",
                        labels: {
                            color: "#4B5563",
                            usePointStyle: true,
                            pointStyle: "circle",
                            padding: 15,
                            font: {size: 14}
                        }
                    },
                    tooltip: {
                        backgroundColor: "#1F2937",
                        titleColor: "#fff",
                        bodyColor: "#D1D5DB",
                        borderColor: "#374151",
                        borderWidth: 1,
                        callbacks: {
                            label: (ctx) => {
                                const value = ctx.parsed;
                                const percent = ((value / total) * 100).toFixed(1);
                                return `${ctx.label}: ${value} (${percent}%)`;
                            }
                        }
                    }
                }
            },
            plugins: [{
                id: 'centerText',
                beforeDraw(chart) {
                    const {width, height} = chart;
                    const ctx = chart.ctx;
                    ctx.restore();
                    const fontSize = (height / 20).toFixed(2);
                    ctx.font = `${fontSize}px sans-serif`;
                    ctx.textBaseline = 'middle';
                    const percentActive = ((active / total) * 100).toFixed(0);
                    const text = `${percentActive}% Active`;
                    const textX = (width - ctx.measureText(text).width) / 2;
                    const textY = height / 2;
                    ctx.fillStyle = '#111827';
                    ctx.fillText(text, textX, textY);
                    ctx.save();
                }
            }]
        });
    }


    // --- Biểu đồ cột: người đăng ký sự kiện theo tháng ---
    if (window.eventParticipantData) {
        const ctx = document.getElementById('eventChart').getContext('2d');
        new Chart(ctx, {
            type: 'bar',
            data: {
                labels: ["Jan", "Feb", "Mar", "Apr", "May", "Jun",
                    "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
                datasets: [{
                    label: "Event Participants",
                    data: window.eventParticipantData,
                    backgroundColor: "#60A5FA", // xanh lá
                    borderColor: "#f9f9f9",
                    borderWidth: 1
                }]
            },
            options: {
                responsive: true,
                scales: {
                    y: {
                        beginAtZero: true,
                        ticks: {
                            stepSize: 1,
                            precision: 0
                        }
                    }
                }
            }
        });
    }

    // --- Biểu đồ cột: group theo tháng ---
    if (window.groupChartData) {
        const ctx = document.getElementById('groupCreatedChart').getContext('2d');

        new Chart(ctx, {
            type: 'bar',
            data: {
                labels: ["Jan", "Feb", "Mar", "Apr", "May", "Jun",
                    "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
                datasets: [{
                    label: "Monthly Posts",
                    data: window.groupChartData,
                    backgroundColor: function (context) {
                        // Gradient bar color
                        const chart = context.chart;
                        const {ctx, chartArea} = chart;

                        if (!chartArea) return null;
                        const gradient = ctx.createLinearGradient(0, chartArea.bottom, 0, chartArea.top);
                        gradient.addColorStop(0, '#3B82F6'); // blue-500
                        gradient.addColorStop(1, '#60A5FA'); // blue-400
                        return gradient;
                    },
                    borderRadius: 8,
                    barThickness: 30
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        display: false
                    },
                    tooltip: {
                        backgroundColor: '#111827', // dark tooltip
                        titleColor: '#ffffff',
                        bodyColor: '#d1d5db',
                        padding: 10,
                        borderColor: '#374151',
                        borderWidth: 1
                    }
                },
                scales: {
                    x: {
                        ticks: {
                            color: '#6B7280', // Tailwind gray-500
                            font: {
                                weight: 'bold'
                            }
                        },
                        grid: {
                            display: false
                        }
                    },
                    y: {
                        beginAtZero: true,
                        ticks: {
                            stepSize: 1,
                            precision: 0,
                            color: '#6B7280'
                        },
                        grid: {
                            color: '#E5E7EB' // Tailwind gray-200
                        }
                    }
                }
            }
        });
    }

    // --- Biểu đồ cột: document theo tháng ---
    if (window.documentChartData) {
        const ctx = document.getElementById('documentCreatedChart').getContext('2d');

        new Chart(ctx, {
            type: 'bar',
            data: {
                labels: ["Jan", "Feb", "Mar", "Apr", "May", "Jun",
                    "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
                datasets: [{
                    label: "Monthly Posts",
                    data: window.documentChartData,
                    backgroundColor: function (context) {
                        // Gradient bar color
                        const chart = context.chart;
                        const {ctx, chartArea} = chart;

                        if (!chartArea) return null;
                        const gradient = ctx.createLinearGradient(0, chartArea.bottom, 0, chartArea.top);
                        gradient.addColorStop(0, '#3B82F6'); // blue-500
                        gradient.addColorStop(1, '#60A5FA'); // blue-400
                        return gradient;
                    },
                    borderRadius: 8,
                    barThickness: 30
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        display: false
                    },
                    tooltip: {
                        backgroundColor: '#111827', // dark tooltip
                        titleColor: '#ffffff',
                        bodyColor: '#d1d5db',
                        padding: 10,
                        borderColor: '#374151',
                        borderWidth: 1
                    }
                },
                scales: {
                    x: {
                        ticks: {
                            color: '#6B7280', // Tailwind gray-500
                            font: {
                                weight: 'bold'
                            }
                        },
                        grid: {
                            display: false
                        }
                    },
                    y: {
                        beginAtZero: true,
                        ticks: {
                            stepSize: 1,
                            precision: 0,
                            color: '#6B7280'
                        },
                        grid: {
                            color: '#E5E7EB' // Tailwind gray-200
                        }
                    }
                }
            }
        });
    }

    // Partner Post mỗi tháng
    if (window.partnerPostChartData) {
        const ctx = document.getElementById('partnerPostCreatedChart').getContext('2d');

        new Chart(ctx, {
            type: 'bar',
            data: {
                labels: ["Jan", "Feb", "Mar", "Apr", "May", "Jun",
                    "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
                datasets: [{
                    label: "Monthly Posts",
                    data: window.partnerPostChartData,
                    backgroundColor: function (context) {
                        // Gradient bar color
                        const chart = context.chart;
                        const {ctx, chartArea} = chart;

                        if (!chartArea) return null;
                        const gradient = ctx.createLinearGradient(0, chartArea.bottom, 0, chartArea.top);
                        gradient.addColorStop(0, '#3B82F6'); // blue-500
                        gradient.addColorStop(1, '#60A5FA'); // blue-400
                        return gradient;
                    },
                    borderRadius: 8,
                    barThickness: 30
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        display: false
                    },
                    tooltip: {
                        backgroundColor: '#111827', // dark tooltip
                        titleColor: '#ffffff',
                        bodyColor: '#d1d5db',
                        padding: 10,
                        borderColor: '#374151',
                        borderWidth: 1
                    }
                },
                scales: {
                    x: {
                        ticks: {
                            color: '#6B7280', // Tailwind gray-500
                            font: {
                                weight: 'bold'
                            }
                        },
                        grid: {
                            display: false
                        }
                    },
                    y: {
                        beginAtZero: true,
                        ticks: {
                            stepSize: 1,
                            precision: 0,
                            color: '#6B7280'
                        },
                        grid: {
                            color: '#E5E7EB' // Tailwind gray-200
                        }
                    }
                }
            }
        });
    }

    // Event mỗi tháng
    if (window.eventChartData) {
        const ctx = document.getElementById('eventCreatedChart').getContext('2d');

        new Chart(ctx, {
            type: 'bar',
            data: {
                labels: ["Jan", "Feb", "Mar", "Apr", "May", "Jun",
                    "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
                datasets: [{
                    label: "Monthly Events",
                    data: window.eventChartData,
                    backgroundColor: function (context) {
                        // Gradient bar color
                        const chart = context.chart;
                        const {ctx, chartArea} = chart;

                        if (!chartArea) return null;
                        const gradient = ctx.createLinearGradient(0, chartArea.bottom, 0, chartArea.top);
                        gradient.addColorStop(0, '#3B82F6'); // blue-500
                        gradient.addColorStop(1, '#60A5FA'); // blue-400
                        return gradient;
                    },
                    borderRadius: 8,
                    barThickness: 30
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        display: false
                    },
                    tooltip: {
                        backgroundColor: '#111827', // dark tooltip
                        titleColor: '#ffffff',
                        bodyColor: '#d1d5db',
                        padding: 10,
                        borderColor: '#374151',
                        borderWidth: 1
                    }
                },
                scales: {
                    x: {
                        ticks: {
                            color: '#6B7280', // Tailwind gray-500
                            font: {
                                weight: 'bold'
                            }
                        },
                        grid: {
                            display: false
                        }
                    },
                    y: {
                        beginAtZero: true,
                        ticks: {
                            stepSize: 1,
                            precision: 0,
                            color: '#6B7280'
                        },
                        grid: {
                            color: '#E5E7EB' // Tailwind gray-200
                        }
                    }
                }
            }
        });
    }


    if (window.privacyLabels || window.privacyCounts) {
        const labels = window.privacyLabels || [];
        const counts = window.privacyCounts || [];

        const totalGroups = counts.reduce((a, b) => a + b, 0);

        const privacyData = {
            labels: labels,
            datasets: [{
                label: 'Group Privacy',
                data: counts,
                backgroundColor: [
                    '#22c55e',   // green
                    'rgba(59, 130, 246, 0.7)',   // blue
                    'rgba(245, 158, 11, 0.7)',   // amber
                    'rgba(239, 68, 68, 0.7)'     // red
                ],
                borderColor: ['#fff'],
                borderWidth: 2,
                hoverOffset: 10
            }]
        };

        const ctx = document.getElementById('privacyChart');
        if (!ctx) return;

        new Chart(ctx, {
            type: 'doughnut',
            data: privacyData,
            options: {
                responsive: true,
                plugins: {
                    legend: {
                        position: 'bottom',
                        labels: {
                            color: '#4B5563',
                            padding: 15,
                            usePointStyle: true,
                            pointStyle: 'circle'
                        }
                    },
                    tooltip: {
                        backgroundColor: '#1F2937',
                        titleColor: '#F9FAFB',
                        bodyColor: '#D1D5DB',
                        borderColor: '#374151',
                        borderWidth: 1,
                        callbacks: {
                            label: (ctx) => `${ctx.label}: ${ctx.raw} groups`
                        }
                    }
                },
                cutout: '80%'
            },
            plugins: [{
                id: 'centerText',
                beforeDraw(chart) {
                    const {width, height} = chart;
                    const ctx = chart.ctx;
                    ctx.restore();
                    const fontSize = (height / 20).toFixed(2);
                    ctx.font = `${fontSize}px sans-serif`;
                    ctx.textBaseline = 'middle';
                    const text = `${totalGroups} Groups`;
                    const textX = Math.round((width - ctx.measureText(text).width) / 2);
                    const textY = height / 2;
                    ctx.fillStyle = '#111827';
                    ctx.fillText(text, textX, textY);
                    ctx.save();
                }
            }]
        });

    }


    // Biểu đồ loại file document
    const chartElement = document.getElementById('fileTypeChart');
    const fileTypeStats = window.fileTypeStats || {};

    const labels = Object.keys(fileTypeStats);
    const dataValues = Object.values(fileTypeStats);

    if (!labels.length || !dataValues.length) {
        chartElement.parentElement.innerHTML = "<p class='text-center text-gray-500'>No data available</p>";
    } else {
        const totalFiles = dataValues.reduce((a, b) => a + b, 0);

        const ctx = chartElement.getContext('2d');
        new Chart(ctx, {
            type: 'doughnut',
            data: {
                labels,
                datasets: [{
                    label: 'Documents',
                    data: dataValues,
                    backgroundColor: [
                        '#4F46E5', '#06B6D4', '#22C55E', '#F59E0B',
                        '#EF4444', '#8B5CF6', '#EC4899', '#10B981'
                    ],
                    borderColor: '#fff',
                    borderWidth: 2,
                    hoverOffset: 10
                }]
            },
            options: {
                cutout: '80%',
                responsive: true,
                plugins: {
                    legend: {
                        position: 'bottom',
                        labels: {
                            color: '#4B5563',
                            usePointStyle: true,
                            pointStyle: 'circle',
                            padding: 15,
                            font: {size: 14}
                        }
                    },
                    tooltip: {
                        backgroundColor: '#1F2937',
                        titleColor: '#fff',
                        bodyColor: '#D1D5DB',
                        borderColor: '#374151',
                        borderWidth: 1,
                        callbacks: {
                            label: (ctx) => {
                                const value = ctx.raw;
                                const percent = ((value / totalFiles) * 100).toFixed(1);
                                return `${ctx.label}: ${value} (${percent}%)`;
                            }
                        }
                    }
                }
            },
            plugins: [{
                id: 'centerText',
                beforeDraw(chart) {
                    const {width, height} = chart;
                    const ctx = chart.ctx;
                    ctx.restore();
                    const fontSize = (height / 20).toFixed(2);
                    ctx.font = `${fontSize}px sans-serif`;
                    ctx.textBaseline = 'middle';
                    const text = `${totalFiles} Files`;
                    const textX = (width - ctx.measureText(text).width) / 2;
                    const textY = height / 2;
                    ctx.fillStyle = '#111827';
                    ctx.fillText(text, textX, textY);
                    ctx.save();
                }
            }]
        });
    }


    // Biểu đồ tài liệu theo môn học
    const subjectChartData = window.subjectDocumentStats;
    const subjectLabels = Object.keys(subjectChartData);
    const subjectCounts = Object.values(subjectChartData);

    new Chart(document.getElementById("subjectChart").getContext("2d"), {
        type: 'bar',
        data: {
            labels: subjectLabels,
            datasets: [{
                label: 'Documents per Subject',
                data: subjectCounts,
                backgroundColor: '#06B6D4'
            }]
        },
        options: {
            responsive: true,
            plugins: {
                title: {
                    display: true,
                    text: 'Top Subjects with Most Documents'
                }
            },
            scales: {
                y: {
                    beginAtZero: true
                }
            }
        }
    });


});


//    // Tỉ lệ số lượng Student và Alumni
//    const ctxPie = document.getElementById('userStatusChart')?.getContext('2d');
//    if (ctxPie) {
//        new Chart(ctxPie, {
//            type: 'pie',
//            data: {
//                labels: ['Alumni', 'Student'],
//                datasets: [{
//                    data: [studentCount, alumniCount],
//                    backgroundColor: ['#3B82F6', '#F59E0B']
//                }]
//            },
//            options: {
//                responsive: true,
//                plugins: {
//                    legend: {
//                        position: 'bottom'
//                    }
//                }
//            }
//        });
//    }
//});


//document.addEventListener("DOMContentLoaded", function () {


//    //// Số lượng bài đăng hàng tháng
//    //const ctxPost = document.getElementById('postChart').getContext('2d');

//    //new Chart(ctxPost, {
//    //    type: 'bar',
//    //    data: {
//    //        labels: ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
//    //        datasets: [{
//    //            label: "Number of posts",
//    //            data: postData,
//    //            backgroundColor: "#4CAF50",
//    //            borderColor: "#388E3C",
//    //            borderWidth: 1
//    //        }]
//    //    },
//    //    options: {
//    //        responsive: true,
//    //        scales: {
//    //            y: {
//    //                beginAtZero: true,
//    //                ticks: {
//    //                    stepSize: 1,
//    //                    precision: 0
//    //                }
//    //            }
//    //        },
//    //        plugins: {
//    //            legend: {
//    //                display: false
//    //            }
//    //        }
//    //    }
//    //});

//    const fileTypeData = @Html.Raw(Json.Serialize(Model.FileTypeStatistics));

//    const labels = Object.keys(fileTypeData);
//    const data = Object.values(fileTypeData);

//    const ctx = document.getElementById('fileTypeChart')?.getContext('2d');
//    if (ctx) {
//        new Chart(ctx, {
//            type: 'pie',
//            data: {
//                labels: labels,
//                datasets: [{
//                    data: data,
//                    backgroundColor: [
//                        '#3B82F6', '#F59E0B', '#10B981', '#EF4444', '#8B5CF6', '#EC4899', '#22D3EE'
//                    ]
//                }]
//            },
//            options: {
//                responsive: true,
//                plugins: {
//                    legend: {
//                        position: 'bottom'
//                    },
//                    tooltip: {
//                        callbacks: {
//                            label: function (context) {
//                                const total = context.dataset.data.reduce((a, b) => a + b, 0);
//                                const value = context.raw;
//                                const percentage = ((value / total) * 100).toFixed(1);
//                                return `${context.label}: ${value} (${percentage}%)`;
//                            }
//                        }
//                    }
//                }
//            }
//        });
//    }

//});
