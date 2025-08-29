// Đóng mở sidebar (User)
let activeSidebar = null;
let animating = false;

function setupSidebarToggle({
                                sidebarId,
                                toggleBtnId,
                                textClass,
                                isLeft = true,
                            }) {
    const sidebar = document.getElementById(sidebarId);
    const toggleBtn = document.getElementById(toggleBtnId);
    const sidebarTexts = sidebar.querySelectorAll(`.${textClass}`);
    const slideOutClass = isLeft ? "-translate-x-full" : "translate-x-full";

    let isExpanded = false; // Giữ riêng từng sidebar
    let localAnimating = false;

    toggleBtn.addEventListener("click", async (e) => {
        e.stopPropagation();

        if (localAnimating || animating) return;
        animating = localAnimating = true;

        const isSameSidebar = activeSidebar?.sidebarId === sidebarId;

        if (activeSidebar && !isSameSidebar) {
            const prev = activeSidebar;

            const prevCollapse = (async () => {
                await exitSidebar(prev.sidebar, prev.sidebarTexts, prev.slideOutClass);
                await enterSidebar(
                    prev.sidebar,
                    prev.sidebarTexts,
                    prev.slideOutClass,
                    false
                );
                prev.isExpanded = false;
            })();

            const currentExpand = (async () => {
                await exitSidebar(sidebar, sidebarTexts, slideOutClass);
                await enterSidebar(sidebar, sidebarTexts, slideOutClass, true);
                isExpanded = true;
            })();

            await Promise.all([prevCollapse, currentExpand]);

            activeSidebar = {
                sidebar,
                sidebarTexts,
                slideOutClass,
                sidebarId,
                isExpanded: true,
            };
            animating = localAnimating = false;
            return;
        }

        if (isExpanded) {
            await exitSidebar(sidebar, sidebarTexts, slideOutClass);
            await enterSidebar(sidebar, sidebarTexts, slideOutClass, false);
            isExpanded = false;
            activeSidebar = null;
            animating = localAnimating = false;
            return;
        }

        await exitSidebar(sidebar, sidebarTexts, slideOutClass);
        await enterSidebar(sidebar, sidebarTexts, slideOutClass, true);
        isExpanded = true;
        activeSidebar = {
            sidebar,
            sidebarTexts,
            slideOutClass,
            sidebarId,
            isExpanded: true,
        };
        animating = localAnimating = false;
    });

    // Gắn listener riêng biệt cho mỗi sidebar
    document.addEventListener("click", async (e) => {
        if (!isExpanded || localAnimating) return;

        const clickedInsideSidebar = sidebar.contains(e.target);
        const clickedToggleBtn = toggleBtn.contains(e.target);

        if (!clickedInsideSidebar && !clickedToggleBtn) {
            localAnimating = true;
            await exitSidebar(sidebar, sidebarTexts, slideOutClass);
            await enterSidebar(sidebar, sidebarTexts, slideOutClass, false);
            isExpanded = false;
            if (activeSidebar?.sidebarId === sidebarId) {
                activeSidebar = null;
            }
            localAnimating = false;
        }
    });
}

function setupMobileSidebarToggle({sidebarId, toggleBtnId, isLeft = true}) {
    const sidebar = document.getElementById(sidebarId);
    const toggleBtn = document.getElementById(toggleBtnId);
    const overlay = document.getElementById("sidebarOverlay");
    const slideOutClass = isLeft ? "-translate-x-full" : "translate-x-full";

    if (!toggleBtn || !sidebar || !overlay) {
        console.warn(`[setupMobileSidebarToggle] Missing element:`, {
            sidebarId,
            toggleBtnId,
        });
        return;
    }

    let isExpanded = false;
    let localAnimating = false;

    toggleBtn.addEventListener("click", async (e) => {
        e.stopPropagation();
        if (localAnimating || animating) return;
        animating = localAnimating = true;

        const isSameSidebar = activeSidebar?.sidebarId === sidebarId;

        // Nếu sidebar khác đang mở thì đóng nó trước
        if (activeSidebar && !isSameSidebar) {
            const prev = activeSidebar;
            await hideMobileSidebar(prev.sidebar, prev.slideOutClass);
            prev.isExpanded = false;
        }

        // Toggle sidebar hiện tại
        if (isExpanded) {
            await hideMobileSidebar(sidebar, slideOutClass);
            isExpanded = false;
            overlay.classList.add("hidden");
            document.body.classList.remove("overflow-hidden");
            activeSidebar = null;
        } else {
            await showMobileSidebar(sidebar, slideOutClass);
            isExpanded = true;
            overlay.classList.remove("hidden");
            document.body.classList.add("overflow-hidden");
            activeSidebar = {
                sidebar,
                slideOutClass,
                sidebarId,
                isExpanded: true,
            };
        }

        animating = localAnimating = false;
    });

    // Click outside
    document
        .getElementById("sidebarOverlay")
        .addEventListener("click", async () => {
            if (!isExpanded || localAnimating) return;
            localAnimating = true;
            await hideMobileSidebar(sidebar, slideOutClass);
            isExpanded = false;
            overlay.classList.add("hidden");
            document.body.classList.remove("overflow-hidden");
            if (activeSidebar?.sidebarId === sidebarId) activeSidebar = null;
            localAnimating = false;
        });

    // ESC key
    document.addEventListener("keydown", async (e) => {
        if (e.key === "Escape" && isExpanded && !localAnimating) {
            localAnimating = true;
            await hideMobileSidebar(sidebar, slideOutClass);
            isExpanded = false;
            overlay.classList.add("hidden");
            document.body.classList.remove("overflow-hidden");
            if (activeSidebar?.sidebarId === sidebarId) activeSidebar = null;
            localAnimating = false;
        }
    });
}

// DESKTOP
async function exitSidebar(sidebar, sidebarTexts, slideOutClass) {
    sidebarTexts.forEach((text) => {
        text.classList.remove("opacity-100", "max-w-xs");
        text.classList.add("opacity-0", "max-w-0");
    });

    sidebar.classList.remove("w-16", "w-56");
    sidebar.classList.add("w-0", slideOutClass);
    await delay(300);
}

// DESKTOP
async function enterSidebar(sidebar, sidebarTexts, slideOutClass, expand) {
    sidebar.classList.remove("w-0", slideOutClass);
    sidebar.classList.add(expand ? "w-56" : "w-16");

    if (expand) {
        await delay(10);
        sidebarTexts.forEach((text) => {
            text.classList.remove("opacity-0", "max-w-0");
            text.classList.add("opacity-100", "max-w-xs");
        });
    }

    await delay(300);
}

// MOBILE
async function showMobileSidebar(sidebar, slideOutClass) {
    sidebar.classList.remove(slideOutClass);
    sidebar.classList.add("translate-x-0");
    await delay(300);
}

async function hideMobileSidebar(sidebar, slideOutClass) {
    sidebar.classList.remove("translate-x-0");
    sidebar.classList.add(slideOutClass);
    await delay(300);
}

function delay(ms) {
    return new Promise((resolve) => setTimeout(resolve, ms));
}

document.addEventListener("DOMContentLoaded", function () {
    setupSidebarToggle({
        sidebarId: "sidebarLeft",
        toggleBtnId: "toggleSidebarLeft",
        textClass: "sidebar-text-left",
        isLeft: true,
    });

    setupSidebarToggle({
        sidebarId: "sidebarRight",
        toggleBtnId: "toggleSidebarRight",
        textClass: "sidebar-text-right",
        isLeft: false,
    });

    setupMobileSidebarToggle({
        sidebarId: "mobileSidebarLeft",
        toggleBtnId: "toggleMobileSidebarLeft",
        isLeft: true,
    });

    setupMobileSidebarToggle({
        sidebarId: "mobileSidebarRight",
        toggleBtnId: "toggleMobileSidebarRight",
        isLeft: false,
    });

    setupMobileSidebarToggle({
        sidebarId: "mobileSidebarDocument",
        toggleBtnId: "toggleMobileSidebarDocument",
        isLeft: true,
    });

    setupMobileSidebarToggle({
        sidebarId: "mobileSidebarPartner",
        toggleBtnId: "toggleMobileSidebarPartner",
        isLeft: true,
    });

    setupMobileSidebarToggle({
        sidebarId: "mobileSidebarGroup",
        toggleBtnId: "toggleMobileSidebarGroup",
        isLeft: true,
    });
    // loadNotifications();

    setupAdminSidebarToggle({
        sidebarId: "sidebarLeftAdmin",
        toggleBtnId: "toggleSidebarLeftAdmin",
        textClass: "sidebar-text-left",
    });

    // Search input - Mobile (User)
    const toggleBtn = document.getElementById("mobile-search-toggle");
    const searchBar = document.getElementById("mobile-search-bar");

    toggleBtn.addEventListener("click", () => {
        const isOpen = searchBar.classList.contains("opacity-100");

        if (isOpen) {
            // Ẩn thanh tìm kiếm
            searchBar.classList.add(
                "opacity-0",
                "-translate-y-4",
                "pointer-events-none"
            );
            searchBar.classList.remove(
                "opacity-100",
                "translate-y-0",
                "pointer-events-auto"
            );
        } else {
            // Hiện thanh tìm kiếm
            searchBar.classList.remove(
                "opacity-0",
                "-translate-y-4",
                "pointer-events-none"
            );
            searchBar.classList.add(
                "opacity-100",
                "translate-y-0",
                "pointer-events-auto"
            );
        }
    });
});

function setupAdminSidebarToggle({sidebarId, toggleBtnId, textClass}) {
    const sidebar = document.getElementById(sidebarId);
    const toggleBtn = document.getElementById(toggleBtnId);
    const sidebarTexts = sidebar.querySelectorAll(`.${textClass}`);

    let isExpanded = true; // Mặc định là mở rộng
    let animating = false;

    toggleBtn.addEventListener("click", async () => {
        if (animating) return;
        animating = true;

        if (isExpanded) {
            // Thu gọn
            sidebar.classList.remove("w-[22%]");
            sidebar.classList.add("w-16");

            sidebarTexts.forEach((text) => {
                text.classList.remove("opacity-100", "max-w-xs");
                text.classList.add("opacity-0", "max-w-0");
            });

            isExpanded = false;
        } else {
            // Mở rộng
            sidebar.classList.remove("w-16");
            sidebar.classList.add("w-[22%]");

            await delay(10); // Cho smooth effect

            sidebarTexts.forEach((text) => {
                text.classList.remove("opacity-0", "max-w-0");
                text.classList.add("opacity-100", "max-w-xs");
            });

            isExpanded = true;
        }

        animating = false;
    });
}

// async function loadNotifications() {
//     const notificationList = document.getElementById("notification-list");
//     if (!notificationList) return;
//     const currentUserId =
//         document.getElementById("currentUserID")?.value ||
//         document.getElementById("currentUserID")?.textContent?.trim() ||
//         document.querySelector('meta[name="user-id"]')?.content;
//     console.log("Current User ID:", currentUserId);
//
//     if (!currentUserId) {
//         notificationList.innerHTML = `<div class="text-center py-6 text-gray-400">Không thể tải thông báo.</div>`;
//         return;
//     }
//
//     notificationList.innerHTML = `<div class="text-center py-6 text-gray-400"><i class="bx bx-loader-alt animate-spin text-2xl"></i></div>`;
//
//     try {
//         const res = await fetch(
//             `https://localhost:9999/api/Notification/user/${currentUserId}`,
//             {credentials: "include"}
//         );
//         if (!res.ok) {
//             if (res.status === 404) {
//                 // Trường hợp không có thông báo nào - hiển thị thông báo thân thiện
//                 notificationList.innerHTML = `<div class="text-center py-6 text-gray-400">
//                     <i class="bx bx-bell-off text-2xl mb-2"></i>
//                     <p>Nothing to see here yet.</p>
//                 </div>`;
//             } else {
//                 // Các lỗi khác
//                 notificationList.innerHTML = `<div class="text-center py-6 text-red-400">Error connecting to API (${res.status}).</div>`;
//             }
//             return;
//         }
//         const data = await res.json();
//         notificationList.innerHTML = "";
//         if (!Array.isArray(data) || data.length === 0) {
//             notificationList.innerHTML = `<div class="text-center py-6 text-gray-400">Không có thông báo.</div>`;
//             return;
//         }
//
//         data.forEach((noti) => {
//             if (noti.type === "Friend") {
//                 notificationList.innerHTML += `
//                     <div class="flex flex-col gap-2 px-4 py-3 hover:bg-gray-50">
//                         <div class="flex items-center gap-2">
//                             <i class="bx bx-user-plus text-xl text-yellow-500"></i>
//                             <span class="flex-1 text-gray-800">${noti.message}</span>
//                         </div>
//                         <div class="flex gap-3 mt-2">
//                             <button class="px-4 py-1.5 rounded bg-green-500 text-white hover:bg-green-600 font-medium"
//                                 onclick="acceptNotificationFriend(${noti.referenceId}, ${currentUserId}, this,${noti.notificationId})">
//                                 Đồng ý
//                             </button>
//                             <button class="px-4 py-1.5 rounded bg-gray-200 text-gray-700 hover:bg-gray-300 font-medium"
//                                 onclick="declineNotificationFriend(${noti.referenceId}, ${currentUserId}, this,${noti.notificationId})">
//                                 Từ chối
//                             </button>
//                         </div>
//                     </div>
//                 `;
//             } else {
//                 notificationList.innerHTML += `
//                     <div class="flex items-start px-4 py-3 hover:bg-gray-50">
//                         <i class="bx bx-bell text-xl text-blue-500 mr-2"></i>
//                         <div>
//                             <p class="text-sm text-gray-800">${noti.message}</p>
//                             <p class="text-xs text-gray-500 mt-1">${new Date(
//                     noti.createdAt
//                 ).toLocaleString()}</p>
//                         </div>
//                     </div>
//                 `;
//             }
//         });
//     } catch (error) {
//         notificationList.innerHTML = `<div class="text-center py-6 text-red-400">Nothing to see here yet.</div>`;
//     }
// }
//
// // Xử lý đồng ý lời mời kết bạn
// async function acceptNotificationFriend(
//     senderId,
//     receiverId,
//     btn,
//     notificationId
// ) {
//     try {
//         btn.disabled = true;
//         btn.innerHTML = `<i class="bx bx-loader-alt animate-spin"></i>`;
//
//         const res = await fetch(
//             `https://localhost:9999/api/Friend/accept-request?user1=${senderId}&user2=${receiverId}`,
//             {
//                 method: "PUT",
//                 credentials: "include",
//                 headers: {"Content-Type": "application/json"},
//             }
//         );
//
//         if (res.ok) {
//             showNotification("Accepted friend request successfully!", "success");
//             if (notificationId) {
//                 try {
//                     const deleteRes = await fetch(
//                         `https://localhost:9999/api/Notification/${notificationId}`,
//                         {
//                             method: "DELETE",
//                             credentials: "include",
//                         }
//                     );
//
//                     if (deleteRes.ok) {
//                         console.log("Notification deleted successfully");
//                         // Xóa thông báo khỏi UI
//                         const notificationElement = btn.closest(".flex.flex-col.gap-2");
//                         if (notificationElement) {
//                             notificationElement.remove();
//                         } else {
//                             btn.parentElement.innerHTML = `<span class="text-green-600 font-semibold">Accepted</span>`;
//                         }
//                     } else {
//                         console.warn("Failed to delete notification:", deleteRes.status);
//                         btn.parentElement.innerHTML = `<span class="text-green-600 font-semibold">Accepted</span>`;
//                     }
//                 } catch (deleteError) {
//                     console.error("Error deleting notification:", deleteError);
//                     btn.parentElement.innerHTML = `<span class="text-green-600 font-semibold">Accepted</span>`;
//                 }
//             } else {
//                 btn.parentElement.innerHTML = `<span class="text-green-600 font-semibold">Accepted</span>`;
//             }
//         } else {
//             try {
//                 btn.disabled = false;
//                 const deleteRes = await fetch(
//                     `https://localhost:9999/api/Notification/${notificationId}`,
//                     {
//                         method: "DELETE",
//                         credentials: "include",
//                     }
//                 );
//                 showNotification(
//                     "Friend request is not valid or has expired.",
//                     "error"
//                 );
//
//                 if (deleteRes.ok) {
//                     console.log("Notification deleted despite friend request error");
//                     const notificationElement = btn.closest(".flex.flex-col.gap-2");
//                     if (notificationElement) {
//                         notificationElement.remove();
//                     }
//                 } else {
//                     console.warn("Failed to delete notification:", deleteRes.status);
//                 }
//             } catch (deleteError) {
//                 console.error("Error deleting notification:", deleteError);
//             }
//         }
//     } catch (error) {
//         console.error("Error accepting friend request:", error);
//         btn.disabled = false;
//         btn.innerHTML = `Accept`;
//         alert("Error accepting friend request!");
//     }
// }
//
// // Xử lý từ chối lời mời kết bạn
// async function declineNotificationFriend(senderId, receiverId, btn, notificationId) {
//     try {
//         btn.disabled = true;
//         btn.innerHTML = `<i class="bx bx-loader-alt animate-spin"></i>`;
//
//         const res = await fetch(
//             `https://localhost:9999/api/Friend/delete-friend?user1=${senderId}&user2=${receiverId}`,
//             {
//                 method: "DELETE",
//                 credentials: "include",
//                 headers: {"Content-Type": "application/json"},
//             }
//         );
//
//         if (res.ok) {
//             if (notificationId) {
//                 try {
//                     const deleteRes = await fetch(
//                         `https://localhost:9999/api/Notification/${notificationId}`,
//                         {
//                             method: "DELETE",
//                             credentials: "include",
//                         }
//                     );
//
//                     if (deleteRes.ok) {
//                         console.log("Notification deleted successfully");
//                         // Xóa thông báo khỏi UI
//                         const notificationElement = btn.closest(".flex.flex-col.gap-2");
//                         if (notificationElement) {
//                             notificationElement.remove();
//                         } else {
//                             btn.parentElement.innerHTML = `<span class="text-gray-600 font-semibold">Declined</span>`;
//                         }
//                     } else {
//                         console.warn("Failed to delete notification:", deleteRes.status);
//                         btn.parentElement.innerHTML = `<span class="text-gray-600 font-semibold">Declined</span>`;
//                     }
//                 } catch (deleteError) {
//                     console.error("Error deleting notification:", deleteError);
//                     btn.parentElement.innerHTML = `<span class="text-gray-600 font-semibold">Declined</span>`;
//                 }
//             } else {
//                 btn.parentElement.innerHTML = `<span class="text-gray-600 font-semibold">Declined</span>`;
//             }
//         } else {
//             btn.disabled = false;
//             try {
//                 btn.disabled = false;
//                 const deleteRes = await fetch(
//                     `https://localhost:9999/api/Notification/${notificationId}`,
//                     {
//                         method: "DELETE",
//                         credentials: "include",
//                     }
//                 );
//                 showNotification(
//                     "Friend request is not valid or has expired.",
//                     "error"
//                 );
//
//                 if (deleteRes.ok) {
//                     console.log("Notification deleted despite friend request error");
//                     const notificationElement = btn.closest(".flex.flex-col.gap-2");
//                     if (notificationElement) {
//                         notificationElement.remove();
//                     }
//                 } else {
//                     console.warn("Failed to delete notification:", deleteRes.status);
//                 }
//             } catch (deleteError) {
//                 console.error("Error deleting notification:", deleteError);
//             }
//
//         }
//     } catch (error) {
//         console.error("Error declining friend request:", error);
//         btn.disabled = false;
//         btn.innerHTML = `Decline`;
//
//     }
// }
