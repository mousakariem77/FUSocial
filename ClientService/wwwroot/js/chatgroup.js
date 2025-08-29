// Variables
let connection = null;
let messageCache = {};
let messageToDelete = null;
let replyToMessageId = null;
let currentGroupId = null;
let currentUserId = null;

function setupChatContainer() {
    const messageContainer = document.getElementById("messageContainer");
    if (messageContainer) {
        // Đặt chiều cao cố định (có thể điều chỉnh theo nhu cầu)
        messageContainer.style.height = "400px";
        messageContainer.style.maxHeight = "400px";
        messageContainer.style.overflowY = "auto";
        messageContainer.style.scrollBehavior = "smooth";

        messageContainer.style.scrollbarWidth = "thin";
        messageContainer.style.scrollbarColor = "#a0aec0 #f7fafc";
    }
}

// Initialize on page load
document.addEventListener("DOMContentLoaded", function () {
    const chatTab = document.getElementById("chat-btn");
    const chatSection = document.getElementById("chat-section");
    setupChatContainer();

    if (chatTab) {
        chatTab.addEventListener('click', function () {
            // Short delay to ensure content is rendered
            setTimeout(() => {
                const messageContainer = document.getElementById('messageContainer');
                if (messageContainer) {
                    messageContainer.scrollTop = messageContainer.scrollHeight;
                }
            }, 100);
        });
    }
    if (!chatTab || !chatSection) return;

    // Get group ID and user ID
    currentGroupId = document.getElementById("groupIdInput")?.value;
    currentUserId = document.getElementById("userInput")?.value;

    if (!currentGroupId || !currentUserId) {
        console.error("Missing group ID or user ID");
        return;
    }

    console.log("Initializing group chat for group:", currentGroupId);

    // Set up SignalR connection
    initializeSignalR();

    // Load initial messages
    loadGroupMessages(currentGroupId);

    // Make textarea auto-expand
    const messageInput = document.getElementById("message");
    if (messageInput) {
        messageInput.addEventListener("input", function () {
            this.style.height = "auto";
            this.style.height = this.scrollHeight + "px";
        });

        // Enter to send, Shift+Enter for new line
        messageInput.addEventListener("keydown", function (e) {
            if (e.key === "Enter" && !e.shiftKey) {
                e.preventDefault();
                sendGroupMessage();
            }
        });
    }

    // Handle message actions (edit, delete, reply)
    document.addEventListener("click", handleMessageActions);
});

// Initialize SignalR connection
function initializeSignalR() {
    connection = new signalR.HubConnectionBuilder()
        .withUrl("/chatHub")
        .withAutomaticReconnect()
        .build();

    connection
        .start()
        .then(function () {
            console.log("SignalR Connected for Group Chat");
        })
        .catch(function (err) {
            console.error("SignalR Connection Error: ", err);
        });

    // Sửa phần này trong hàm initializeSignalR()
    connection.on("ReceiveGroupMessage", function (senderId, messageObj) {
        console.log("Group message received:", senderId, messageObj);

        // Kiểm tra nếu messageObj là một chuỗi JSON
        if (typeof messageObj === "string") {
            try {
                messageObj = JSON.parse(messageObj);
            } catch (e) {
                console.error("Error parsing message object:", e);
            }
        }

        // Kiểm tra nếu senderId là null, có thể cần dùng messageObj.senderId thay thế
        if (!senderId && messageObj.senderId) {
            senderId = messageObj.senderId;
        }

        // Kiểm tra tin nhắn thuộc group hiện tại
        if (messageObj && messageObj.groupId == currentGroupId) {
            console.log("Message belongs to current group, adding to UI");
            // Lưu tin nhắn vào cache
            messageCache[messageObj.messageId] = messageObj;

            // Xác định xem tin nhắn là gửi đi hay nhận về
            const isSent = senderId == currentUserId;

            // Thêm tin nhắn vào UI
            appendMessage(messageObj, isSent);

            // Cuộn xuống cuối cùng để hiển thị tin nhắn mới nhất
            scrollToBottom();
        } else {
            console.warn("Message doesn't belong to current group or is invalid", {
                messageObj,
                currentGroupId,
            });
        }
    });
    // Listen for message edits
    connection.on("MessageEdited", function (messageId, newContent) {
        console.log("Message edited:", messageId, newContent);

        const msgDiv = document.querySelector(
            `.message-item[data-message-id='${messageId}'] .message-content`
        );
        if (msgDiv) {
            msgDiv.textContent = newContent;
        }
    });

    // Listen for message deletions
    connection.on("MessageDeleted", function (messageId) {
        console.log("Message deleted:", messageId);

        const msgDiv = document.querySelector(
            `.message-item[data-message-id='${messageId}']`
        );
        if (msgDiv) {
            msgDiv.remove();
        }

        delete messageCache[messageId];
    });
}

// Load group messages
// Load group messages
async function loadGroupMessages(groupId) {
    try {
        const messageContainer = document.getElementById("messageContainer");

        if (!messageContainer) return;

        messageContainer.innerHTML = `
            <div class="text-center text-gray-500 py-8">
                <i class="bx bx-message-dots text-4xl mb-2 animate-pulse"></i>
                <p>Loading messages...</p>
            </div>
        `;

        const response = await fetch(
            `https://localhost:9999/api/Chat/GetGroupMessages/${groupId}`,
            {
                credentials: "include",
            }
        );

        if (!response.ok) {
            throw new Error(`Failed to load messages: ${response.status}`);
        }

        let data = await response.json();

        if (!data || data.length === 0) {
            messageContainer.innerHTML = `
                <div class="text-center text-gray-500 py-8">
                    <i class="bx bx-message-alt-x text-4xl mb-2"></i>
                    <p>No messages yet</p>
                    <p class="text-sm mt-2">Be the first to send a message!</p>
                </div>
            `;
            return;
        }

        // Sắp xếp tin nhắn theo thời gian tạo (từ cũ đến mới)
        data.sort((a, b) => new Date(a.createdAt) - new Date(b.createdAt));

        messageContainer.innerHTML = "";

        // Lưu tất cả tin nhắn vào cache
        data.forEach((message) => {
            messageCache[message.messageId] = message;
            appendMessage(message, message.senderId == currentUserId);
        });

        // Cuộn xuống cuối cùng để hiển thị tin nhắn mới nhất
        scrollToBottom();
    } catch (error) {
        console.error("Error loading group messages:", error);

        const messageContainer = document.getElementById("messageContainer");
        if (messageContainer) {
            messageContainer.innerHTML = `
                <div class="text-center text-red-500 py-8">
                    <i class="bx bx-error-circle text-4xl mb-2"></i>
                    <p>Failed to load messages</p>
                    <button class="mt-3 px-4 py-2 bg-blue-500 text-white rounded-lg" 
                            onclick="loadGroupMessages(${currentGroupId})">
                        Try Again
                    </button>
                </div>
            `;
        }
    }
}

// Send group message
// Cập nhật hàm sendGroupMessage()
async function sendGroupMessage() {
    const messageInput = document.getElementById("message");

    if (!messageInput) return;

    const message = messageInput.value.trim();

    if (!message) return;

    // Hiển thị đang gửi
    const sendBtn = document.querySelector(
        'button[onclick="sendGroupMessage()"]'
    );
    if (sendBtn) {
        sendBtn.disabled = true;
        sendBtn.innerHTML = '<i class="bx bx-loader-alt animate-spin"></i>';
    }

    try {
        // Lưu lại tin nhắn đang soạn
        const pendingMessage = {
            content: message,
            senderId: parseInt(currentUserId),
            groupId: parseInt(currentGroupId),
            createdAt: new Date().toISOString(),
            replyToMessageId: replyToMessageId || null,
            // Tạo ID tạm thời cho tin nhắn
            messageId: "pending-" + Date.now(),
        };

        // Thêm tin nhắn vào UI ngay lập tức (với trạng thái đang gửi)
        //  appendMessage(pendingMessage, true);
        scrollToBottom();

        // Gửi tin nhắn qua SignalR
        await connection.invoke(
            "SendMessageToGroup",
            parseInt(currentGroupId),
            message
        );

        // Reset input
        messageInput.value = "";
        messageInput.style.height = "auto";

        // Reset reply state
        if (replyToMessageId) {
            cancelReply();
        }
    } catch (err) {
        console.error("Error sending message:", err);

        // Hiển thị thông báo lỗi
        const errorDiv = document.createElement("div");
        errorDiv.className =
            "p-2 bg-red-100 text-red-700 text-sm rounded mb-2 flex justify-between";
        errorDiv.innerHTML = `
            <span>Failed to send message. Please try again.</span>
            <button class="text-red-500 hover:text-red-700" onclick="this.parentNode.remove()">×</button>
        `;

        const messageContainer = document.getElementById("messageContainer");
        if (messageContainer) {
            messageContainer.appendChild(errorDiv);
            scrollToBottom();
        }
    } finally {
        // Khôi phục nút gửi
        if (sendBtn) {
            sendBtn.disabled = false;
            sendBtn.innerHTML = '<i class="bx bx-send"></i>';
        }
    }
}

function getStatusIcon(status) {
    if (status === "edited") {
        return '<i class="bx bx-edit-alt text-gray-100"></i>';
    }
    return '<i class="bx bx-check text-green-400"></i>'; // default 'sent' status
}

// Append message to UI
// Append message to UI
function appendMessage(message, isSent) {
    const messageContainer = document.getElementById("messageContainer");

    if (!messageContainer) return;

    // Create message element
    const messageDiv = document.createElement("div");
    messageDiv.className = `message-item flex mb-4 ${
        isSent ? "justify-end" : "justify-start"
    }`;
    messageDiv.setAttribute("data-message-id", message.messageId);

    // Format time - xử lý trường hợp createdAt có thể là null hoặc không đúng định dạng
    let timeStr = "Just now";
    if (message.createdAt) {
        try {
            const createdAt = new Date(message.createdAt);
            if (!isNaN(createdAt.getTime())) {
                timeStr = createdAt.toLocaleTimeString([], {
                    hour: "2-digit",
                    minute: "2-digit",
                });
            }
        } catch (e) {
            console.warn("Invalid date format:", message.createdAt);
        }
    }

    // Xử lý nội dung tin nhắn an toàn (tránh XSS)
    const content = message.content
        ? message.content.replace(/</g, "&lt;").replace(/>/g, "&gt;")
        : "";

    // Xử lý tên người gửi
    let senderName = "";
    if (!isSent) {
        if (message.senderName) {
            senderName = `<div class="text-xs text-gray-500 mb-1">${message.senderName}</div>`;
        } else {
            // // Hiển thị tạm thời userId, sau đó fetch tên thật và cập nhật lại
            const nameDivId = `sender-name-${message.messageId}`;
            senderName = `<div class="text-xs text-gray-500 mb-1" id="${nameDivId}">User ${message.senderId}</div>`;
            getSenderName(message.senderId).then((name) => {
                const el = document.getElementById(nameDivId);
                if (el) el.textContent = name;
            });
        }
    }
    // Handle reply
    let replyHtml = "";
    if (message.replyToMessageId) {
        const replyToMessage = messageCache[message.replyToMessageId];
        if (replyToMessage) {
            const replyContent = replyToMessage.content
                ? replyToMessage.content
                    .replace(/</g, "&lt;")
                    .replace(/>/g, "&gt;")
                    .substring(0, 50)
                : "";

            replyHtml = `
                <div class="bg-gray-100 p-2 rounded mb-2 reply-content">
                    <p class="text-xs text-blue-600">Reply to</p>
                    <p class="text-sm text-gray-800">${replyContent}${
                replyToMessage.content && replyToMessage.content.length > 50
                    ? "..."
                    : ""
            }</p>
                </div>
            `;
        }
    }

    messageDiv.innerHTML = `
        <div class="relative max-w-[70%]">
            ${senderName}
            <div class="bg-${
        isSent ? "blue-500 text-white" : "gray-100 text-gray-800"
    } rounded-lg p-3 shadow">
                ${replyHtml}
                <div class="message-content">${content}</div>
                <div class="flex items-center justify-between mt-2">
                    <span class="text-xs ${
        isSent ? "text-blue-200" : "text-gray-500"
    }">${timeStr}</span>
                    <div class="flex items-center">
                       
                        ${
        isSent
            ? `
                             <span class="ml-1 message-status text-xs text-white-400">
            ${message.status === "edited" ? "edited" : ""}
            ${getStatusIcon(message.status)}
        </span>
                            <div class="relative ml-1">
                                <button class="message-options text-${
                isSent ? "white" : "gray-500"
            } hover:opacity-75">
                                    <i class="bx bx-dots-horizontal-rounded text-sm"></i>
                                </button>
                                <div class="message-menu hidden absolute right-0 mt-1 bg-white rounded shadow z-10 w-24">
                                                               <button class="edit-message-btn w-full text-left px-3 py-1 text-sm text-gray-800 hover:bg-gray-100">
                                    <i class="bx bx-edit mr-1 text-gray-800"></i> Edit
                                </button>
                                    <button class="delete-message-btn w-full text-left px-3 py-1 text-sm text-red-600 hover:bg-gray-100">
                                        <i class="bx bx-trash mr-1"></i> Delete
                                    </button>
                                </div>
                            </div>
                        `
            : ""
    }
                    </div>
                </div>
            </div>
        </div>
    `;

    // Add message to container
    messageContainer.appendChild(messageDiv);

    // Set up message menu dropdown
    const optionsBtn = messageDiv.querySelector(".message-options");
    if (optionsBtn) {
        optionsBtn.addEventListener("click", function (e) {
            e.stopPropagation();
            const menu = this.nextElementSibling;
            menu.classList.toggle("hidden");

            // Close when clicking outside
            document.addEventListener("click", function hideMenu(e) {
                if (!menu.contains(e.target) && !optionsBtn.contains(e.target)) {
                    menu.classList.add("hidden");
                    document.removeEventListener("click", hideMenu);
                }
            });
        });
    }
}

const userNameCache = {};

async function getSenderName(userId) {
    if (userNameCache[userId]) return userNameCache[userId];
    try {
        const res = await fetch(
            `https://localhost:9999/api/User/profile/${userId}`,
            {credentials: "include"}
        );
        if (res.ok) {
            const data = await res.json();
            const name = data?.result?.fullName || `User ${userId}`;
            userNameCache[userId] = name;
            return name;
        }
    } catch (e) {
        console.error("Failed to fetch user name:", e);
    }
    return `User ${userId}`;
}

// Handle message actions (reply, edit, delete)
function handleMessageActions(e) {
    // Reply to message
    if (e.target.closest(".reply-message-btn")) {
        const messageItem = e.target.closest(".message-item");
        const messageId = messageItem.getAttribute("data-message-id");
        const content = messageItem.querySelector(".message-content").textContent;

        replyToMessageId = messageId;

        const replyPreview = document.getElementById("replyPreview");
        if (replyPreview) {
            replyPreview.innerHTML = `
                <div>
                    <div class="text-xs text-blue-600">Replying to</div>
                    <p class="text-sm text-gray-800">${content.substring(
                0,
                50
            )}${content.length > 50 ? "..." : ""}</p>
                </div>
                <button class="text-gray-500 hover:text-gray-700" onclick="cancelReply()">
                    <i class="bx bx-x"></i>
                </button>
            `;
            replyPreview.classList.remove("hidden");
        }

        document.getElementById("message")?.focus();
    }

    // Edit message
    if (e.target.closest(".edit-message-btn")) {
        const messageItem = e.target.closest(".message-item");
        const messageContent = messageItem.querySelector(".message-content");
        const messageId = messageItem.getAttribute("data-message-id");
        const originalContent = messageContent.textContent;

        // Replace content with input
        const input = document.createElement("textarea");
        input.className =
            "w-full p-2 border border-blue-300 rounded text-gray-800 edit-message-input";
        input.value = originalContent;
        messageContent.replaceWith(input);

        // Add save button
        const actionsDiv = messageItem.querySelector(".flex.items-center");
        const saveBtn = document.createElement("button");
        saveBtn.className = "save-edit-btn text-blue-500 ml-2";
        saveBtn.innerHTML = '<i class="bx bx-check"></i>';
        actionsDiv.prepend(saveBtn);

        // Focus input
        input.focus();

        // Enter to save
        input.addEventListener("keydown", function (e) {
            if (e.key === "Enter" && !e.shiftKey) {
                e.preventDefault();
                saveBtn.click();
            }
        });
    }

    // Save edited message
    if (e.target.closest(".save-edit-btn")) {
        const messageItem = e.target.closest(".message-item");
        const input = messageItem.querySelector(".edit-message-input");
        const messageId = messageItem.getAttribute("data-message-id");
        const newContent = input.value.trim();

        if (!newContent) return;

        fetch("https://localhost:9999/api/Chat/EditMessage", {
            method: "PUT",
            headers: {"Content-Type": "application/json"},
            credentials: "include",
            body: JSON.stringify({
                messageId: parseInt(messageId),
                newContent: newContent,
            }),
        })
            .then((res) => {
                if (!res.ok) throw new Error("Failed to edit message");
                return res.json();
            })
            .then(() => {
                // The message update will come through SignalR

                // Remove edit input and save button
                const saveBtn = messageItem.querySelector(".save-edit-btn");
                if (saveBtn) saveBtn.remove();

                const newDiv = document.createElement("div");
                newDiv.className = "message-content";
                newDiv.textContent = newContent;
                input.replaceWith(newDiv);
                const statusSpan = messageItem.querySelector(".message-status");
                if (statusSpan) {
                    statusSpan.innerHTML = ` ${getStatusIcon("edited")}`;
                }
            })
            .catch((err) => {
                console.error("Error editing message:", err);
                alert("Failed to edit message");
            });
    }

    // Delete message
    if (e.target.closest(".delete-message-btn")) {
        const messageItem = e.target.closest(".message-item");
        const messageId = messageItem.getAttribute("data-message-id");

        messageToDelete = messageItem;

        const modal = document.getElementById("deleteMessageModal");
        if (modal) modal.classList.remove("hidden");
    }

    // Cancel delete
    if (e.target.id === "cancelDeleteMsg") {
        const modal = document.getElementById("deleteMessageModal");
        if (modal) modal.classList.add("hidden");
        messageToDelete = null;
    }

    // Confirm delete
    if (e.target.id === "confirmDeleteMsg") {
        const messageId = messageToDelete.getAttribute("data-message-id");

        fetch(`https://localhost:9999/api/Chat/DeleteMessageById/${messageId}`, {
            method: "DELETE",
            credentials: "include"
        })
            .then((res) => {
                if (!res.ok) throw new Error("Failed to delete message");
                messageToDelete.remove();
                delete messageCache[messageId];
                messageToDelete = null;


                // Message will be removed by SignalR
                const modal = document.getElementById("deleteMessageModal");
                if (modal) modal.classList.add("hidden");
            })
            .catch((err) => {
                console.error("Error deleting message:", err);
                alert("Failed to delete message");
            });
    }
}

// Cancel reply
function cancelReply() {
    replyToMessageId = null;
    const replyPreview = document.getElementById("replyPreview");
    if (replyPreview) {
        replyPreview.classList.add("hidden");
        replyPreview.innerHTML = "";
    }
}

// Scroll to bottom of messages
function scrollToBottom() {
    const messageContainer = document.getElementById("messageContainer");
    if (messageContainer) {
        messageContainer.scrollTop = messageContainer.scrollHeight;
    }
}
