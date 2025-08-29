const connection = new signalR.HubConnectionBuilder()
    .withUrl("/chatHub")
    .withAutomaticReconnect()
    .build();

connection
    .start()
    .then(function () {
        console.log("Kết nối thành công đến Hub!");
    })
    .catch(function (err) {
        console.error("Kết nối đến Hub thất bại:", err.toString());
    });

connection.onclose(() => {
    showAlert("Lost connection to server.", "error");
});
const originalInvoke = connection.invoke;
connection.invoke = function (methodName, ...args) {
    console.log(`Invoking ${methodName} with args:`, args);
    return originalInvoke
        .call(this, methodName, ...args)
        .then((result) => {
            console.log(`${methodName} completed successfully:`, result);
            return result;
        })
        .catch((error) => {
            console.error(`${methodName} failed:`, error);
            console.error("Error details:", {
                name: error.name,
                message: error.message,
                stack: error.stack,
            });
            throw error;
        });
};
let replyToMessageId = null;

document.addEventListener("DOMContentLoaded", function () {
    scrollToBottom();

    const optionsButton = document.getElementById("optionsButton");
    const optionsMenu = document.getElementById("optionsMenu");

    if (optionsButton && optionsMenu) {
        optionsButton.addEventListener("click", function (e) {
            e.stopPropagation();
            optionsMenu.classList.toggle("hidden");
        });

        // Đóng menu khi click ra ngoài
        document.addEventListener("click", function (e) {
            if (
                !optionsButton.contains(e.target) &&
                !optionsMenu.contains(e.target)
            ) {
                optionsMenu.classList.add("hidden");
            }
        });
    }

    // Kiểm tra quyền microphone khi trang được tải
    const audioCallButton = document.getElementById("audioCallButton");
    if (audioCallButton) {
        audioCallButton.addEventListener("click", function () {
            const receiverId = parseInt(
                document.getElementById("receiverInput").value
            );
            if (!isNaN(receiverId)) {
                startAudioCall(receiverId);
            }
        });
    }

});

function showAlert(message, type = 'info') {
    // Tạo container nếu chưa tồn tại
    let container = document.getElementById('notification-container');
    if (!container) {
        container = document.createElement('div');
        container.id = 'notification-container';
        container.className = 'fixed top-4 right-4 z-50 flex flex-col gap-2';
        document.body.appendChild(container);
    }

    // Tạo notification
    const notification = document.createElement('div');
    notification.className = `
        flex items-center gap-2 p-4 min-w-[300px] rounded-lg shadow-lg 
        transform translate-x-[120%] transition-all duration-300
        ${type === 'error' ? 'bg-red-500 text-white' :
        type === 'success' ? 'bg-green-500 text-white' :
            'bg-blue-500 text-white'}
    `;

    // Icon based on type
    const icon = type === 'error' ? 'bx-x-circle' :
        type === 'success' ? 'bx-check-circle' :
            'bx-info-circle';

    notification.innerHTML = `
        <i class="bx ${icon} text-xl"></i>
        <p class="flex-1">${message}</p>
        <button class="text-white hover:text-gray-200 transition-colors">
            <i class="bx bx-x text-xl"></i>
        </button>
    `;

    container.appendChild(notification);

    // Animation
    requestAnimationFrame(() => {
        notification.style.transform = 'translateX(0)';
    });

    // Close button
    const closeBtn = notification.querySelector('button');
    closeBtn.onclick = () => {
        notification.style.transform = 'translateX(120%)';
        setTimeout(() => notification.remove(), 300);
    };

    // Auto close after 3 seconds
    setTimeout(() => {
        if (notification.parentElement) {
            notification.style.transform = 'translateX(120%)';
            setTimeout(() => notification.remove(), 300);
        }
    }, 3000);
}

async function sendMessage(nguoiNhan, nguoiGui) {
    var message = document.getElementById("message").value;
    if (typeof nguoiNhan === "undefined" || typeof nguoiGui === "undefined") {
        nguoiNhan = parseInt(document.getElementById("receiverInput").value);
        nguoiGui = parseInt(document.getElementById("userInput").value);
    }
    if (!nguoiNhan || !message) {
        showAlert("Please enter a valid receiver and message.", "error");
        return;
    }

    if (nguoiNhan === nguoiGui) {
        showAlert("You cannot send a message to yourself.", "error");
        return;
    }

    if (connection.state === signalR.HubConnectionState.Connected) {
        try {
            await connection
                .invoke(
                    "SendMessageToUser",
                    nguoiNhan,
                    message.toString(),
                    replyToMessageId ? Number(replyToMessageId) : null
                )
                .then(() => {
                    // Reset trạng thái reply sau khi gửi
                    replyToMessageId = null;
                    replyToContent = null;
                    document.getElementById("replyPreview").classList.add("hidden");
                    document.getElementById("replyPreview").innerHTML = "";
                });
            console.log("Gửi reply với replyToMessageId:", replyToMessageId);
            console.log("Tin nhắn đã được gửi thành công.");
            document.getElementById("message").value = "";
            document.querySelector(".chat-container").scrollTop =
                document.querySelector(".chat-container").scrollHeight;
        } catch (err) {
            showAlert("Error sending message: " + err.message, "error");
            console.error("Lỗi khi gửi tin nhắn:", err);
            console.error("Tên lỗi:", err.name);
            console.error("Thông báo lỗi:", err.message);
            console.error("Stack trace:", err.stack);
        }
    } else {
        showAlert("Can not send message, connection is not established.", "error");
    }
}

connection.on("MessageEdited", function (messageId, newContent) {
    console.log("MessageEdited received", messageId, newContent);
    const msgDiv = document.querySelector(
        `.message-item[data-message-id='${messageId}'] .message-content`
    );
    if (msgDiv) {
        msgDiv.textContent = newContent;
    }
});
document.addEventListener("click", function (e) {
    // Đóng tất cả menu khi click ngoài
    document
        .querySelectorAll(".message-menu")
        .forEach((menu) => menu.classList.add("hidden"));
    if (e.target.closest(".reply-message-btn")) {
        const btn = e.target.closest(".reply-message-btn");
        replyToMessageId = btn.getAttribute("data-message-id");
        const messageItem = btn.closest(".message-item");
        const replyContent =
            messageItem.querySelector(".message-content .text-base")?.textContent ||
            messageItem.querySelector(".message-content .text-sm")?.textContent ||
            "";
        replyToContent = replyContent;
        document.getElementById("replyPreview").classList.remove("hidden");
        document.getElementById("replyPreview").innerHTML = `
            <div class="bg-blue-100 text-blue-800 px-2 py-1 rounded mb-2 flex items-center">
                <span class="mr-2"><i class="bx bx-reply"></i></span>
                <span class="truncate">${replyToContent}</span>
                <button id="cancelReply" class="ml-2 text-red-500"><i class="bx bx-x"></i></button>
            </div>
        `;
    }
    if (e.target.closest("#cancelReply")) {
        replyToMessageId = null;
        replyToContent = null;
        document.getElementById("replyPreview").classList.add("hidden");
        document.getElementById("replyPreview").innerHTML = "";
    }
    if (e.target.closest(".message-options")) {
        e.stopPropagation();
        const menu = e.target
            .closest(".message-item")
            .querySelector(".message-menu");
        if (menu) menu.classList.toggle("hidden");
    }
    if (e.target.closest(".edit-message-btn")) {
        e.stopPropagation();
        const messageItem = e.target.closest(".message-item");
        const contentDiv =
            messageItem.querySelector(".message-content .text-base") ||
            messageItem.querySelector(".message-content .text-sm");
        if (!contentDiv) return;
        const oldContent = contentDiv.textContent;

        // Tạo input và button mới
        const input = document.createElement("input");
        input.type = "text";
        input.className = "edit-message-input text-sm border rounded px-2 py-1";
        input.value = oldContent;
        input.style.width = "80%";

        const saveBtn = document.createElement("button");
        saveBtn.className = "save-edit-btn ml-2 text-green-600";
        saveBtn.innerHTML = '<i class="bx bx-check"></i>';

        // Thay thế contentDiv bằng input và nút save
        contentDiv.replaceWith(input, saveBtn);

        const menu = messageItem.querySelector(".message-menu");
        if (menu) menu.classList.add("hidden");

        input.focus();
        input.addEventListener("keydown", function (ev) {
            if (ev.key === "Enter") {
                ev.preventDefault();
                saveBtn.click();
            }
        });
    }
    if (e.target.closest(".delete-message-btn")) {
        e.stopPropagation();
        messageToDelete = e.target.closest(".message-item");
        document.getElementById("deleteMessageModal").classList.remove("hidden");
    }
    if (e.target.id === "cancelDeleteMsg") {
        document.getElementById("deleteMessageModal").classList.add("hidden");
        messageToDelete = null;
    }
    if (e.target.id === "confirmDeleteMsg") {
        if (!messageToDelete) return;
        const messageId = messageToDelete.getAttribute("data-message-id");
        document.getElementById("deleteMessageModal").classList.add("hidden");
        messageToDelete.remove();

        fetch(`https://localhost:9999/api/Chat/DeleteMessageById/${messageId}`, {
            method: "DELETE",
            credentials: "include",
        }).then((res) => {
            if (res.ok) {
                delete messageCache[messageId];
            } else {
                console.log("Delete message failed!");
            }
        });
        messageToDelete = null;
    }
    if (e.target.closest(".save-edit-btn")) {
        e.stopPropagation();
        const messageItem = e.target.closest(".message-item");
        const input = messageItem.querySelector(".edit-message-input");
        const messageId = messageItem.getAttribute("data-message-id");
        const newContent = input.value;
        fetch(`https://localhost:9999/api/Chat/EditMessage`, {
            credentials: "include",
            method: "PUT",
            headers: {"Content-Type": "application/json"},
            body: JSON.stringify({messageId: parseInt(messageId), newContent}),
        })
            .then((res) => (res.ok ? res.json() : Promise.reject(res)))
            .then(() => {
                // Tạo lại div content mới
                const newDiv = document.createElement("div");
                newDiv.className = "text-base flex-1 text-gray-800";
                newDiv.textContent = newContent;
                input.replaceWith(newDiv);

                // Xóa nút save-edit-btn nếu còn
                const saveBtn = messageItem.querySelector(".save-edit-btn");
                if (saveBtn) saveBtn.remove();

                // Cập nhật trạng thái
                const statusSpan = messageItem.querySelector('.message-status');
                if (statusSpan) {
                    statusSpan.innerHTML = `edited ${getStatusIcon('edited')}`;
                }
            })
            .catch(() => showAlert("Failed to edit message. Please try again.", "error"));
    }
});
const messageCache = {};
connection.on("ReceiveMessage", async function (nguoiGui, message) {
    console.log(`Người Gửi: ${nguoiGui} - Tin Nhắn:`, message);

    const currentUserId = parseInt(document.getElementById("userInput").value);
    const senderId = parseInt(nguoiGui);
    const messageClass = senderId === currentUserId ? "sent" : "received";
    const messageContainer = document.getElementById("messageContainer");
    const replyToMessageId = message.replyToMessageId ?? message.ReplyToMessageId;
    const messageId = message.messageId ?? message.MessageId ?? message.id;
    const content = message.content || message.Content;
    messageCache[messageId] = content;

    const like = message.like ?? false;
    const status = message.status || "Sent";
    const canEdit =
        senderId === currentUserId &&
        content !== "sent" &&
        content !== "📞 The call ended";
    let editMenu = "";
    let replyHtml = "";
    if (replyToMessageId) {
        let repliedContent = messageCache[replyToMessageId];
        if (!repliedContent) {
            try {
                const res = await fetch(
                    `https://localhost:9999/api/Chat/GetMessageById/${replyToMessageId}`,
                    {
                        credentials: "include",
                    }
                );
                if (res.ok) {
                    const data = await res.json();
                    repliedContent =
                        data.content || data.Content || "(Không tìm thấy nội dung)";
                    messageCache[replyToMessageId] = repliedContent;
                } else {
                    repliedContent = "(Tin nhắn đã bị xóa hoặc không tồn tại)";
                }
            } catch {
                repliedContent = "(Không thể tải nội dung)";
            }
        }
        replyHtml = `<div class="text-xs text-blue-600 bg-blue-50 rounded px-2 py-1 mb-1">
            <i class="bx bx-reply"></i>
            Replying to: <span class="font-semibold">${repliedContent}</span>
        </div>`;
    }

    if (canEdit) {
        editMenu = `
            <button class="message-options absolute top-2 right-2">
                <i class="bx bx-dots-horizontal-rounded"></i>
            </button>
            <div class="message-menu hidden absolute right-0 mt-8 w-24 bg-white rounded shadow z-10">
                <button class="edit-message-btn w-full text-left px-4 py-2 text-sm hover:bg-gray-100">
                    <i class="bx bx-edit"></i> Edit
                </button>
            </div>
        `;
    }

    var messageDiv = document.createElement("div");
    messageDiv.classList.add(
        "message-item",
        "flex",
        "items-end",
        "space-x-3",
        messageClass,
        "relative"
    );
    messageDiv.setAttribute("data-message-id", messageId);
    const replyButton = `
    <button class="reply-message-btn ml-2 text-blue-500" data-message-id="${messageId}" title="Reply">
        <i class="bx bx-reply"></i>
    </button>
`;
    messageDiv.innerHTML = `
    <div class="absolute -bottom-2 ${
        messageClass === "sent" ? "-right-2" : "-left-2"
    } z-30">
        <button class="like-message-btn bg-white rounded-full shadow p-1"
            data-message-id="${messageId}"
            data-liked="${like ? "true" : "false"}"
            title="Like">
            <i class="bx bx-heart" style="color:${
        like ? "red" : "#9ca3af"
    };font-size:1.3rem"></i>
        </button>
    </div>
    <div class="bg-gray-100 p-4 shadow message-content flex flex-col relative">
        ${replyHtml}
        <div class="text-base flex-1 text-gray-800">${content}</div>
        <div class="flex items-center justify-between mt-3">
            <span class="text-xs text-gray-400 message-status">
            ${message.status === 'edited' ? 'edited' : ''}
            ${getStatusIcon(message.status)}
        </span>
            <div class="flex items-center space-x-2 ml-auto">
                <button class="reply-message-btn bg-white rounded-full shadow p-1 text-blue-500"
                        data-message-id="${messageId}"
                        title="Reply">
                    <i class="bx bx-reply"></i>
                </button>
                ${
        canEdit
            ? `<div class="relative inline-block">
                            <button class="message-options ml-1 bg-white rounded-full shadow p-1">
                                <i class="bx bx-dots-horizontal-rounded"></i>
                            </button>
                            <div class="message-menu hidden absolute right-0 bottom-8 w-24 bg-white rounded shadow z-40">
                                <button class="edit-message-btn w-full text-left px-4 py-2 text-sm hover:bg-gray-100">
                                    <i class="bx bx-edit"></i> Edit
                                </button>
                                <button class="delete-message-btn w-full text-left px-4 py-2 text-sm text-red-600 hover:bg-gray-100">
                    <i class="bx bx-trash"></i> Delete
                </button>
                            </div>
                        </div>`
            : ""
    }
            </div>
        </div>
    </div>
`;
    messageContainer.appendChild(messageDiv);
    setTimeout(() => {
        messageContainer.scrollTo({
            top: messageContainer.scrollHeight,
            behavior: "smooth",
        });
    }, 100);
});

// connection.on("ReceiveMessage", function (message) {
//     // message là object: { id, content, like, senderId }
//     const currentUserId = parseInt(document.getElementById("userInput").value);
//     const senderId = parseInt(message.senderId);
//     const messageClass = senderId === currentUserId ? "sent" : "received";
//     const messageContainer = document.getElementById("messageContainer");

//     var messageDiv = document.createElement("div");
//     messageDiv.classList.add("message-item", "flex", "items-end", "space-x-3", messageClass);
//     messageDiv.setAttribute("data-message-id", message.id); // Để edit cũng dùng được
//     console.log("ReceiveMessage object:", message);

//     messageDiv.innerHTML = `
//         <div class="bg-gray-100 p-3 rounded-lg max-w-xl break-words relative message-content">
//             <p class="text-sm">${message.Content.content}</p>
//             <span class="text-xs text-gray-500 message-status">Sent</span>
//             <button class="like-message-btn absolute bottom-2 right-10"
//                 data-message-id="${message.Content.id}"
//                 data-liked="${message.Content.Like === true ? "true" : "false"}"
//                 title="Like">
//                 <i class="bx bx-like" style="color:${message.like === true ? "red" : "gray"}"></i>
//             </button>
//             ${
//                 (senderId === currentUserId && message.content !== "sent" && message.content !== "📞 The call ended")
//                 ? `
//                 <button class="message-options absolute top-2 right-2">
//                     <i class="bx bx-dots-horizontal-rounded"></i>
//                 </button>
//                 <div class="message-menu hidden absolute right-0 mt-8 w-24 bg-white rounded shadow z-10">
//                     <button class="edit-message-btn w-full text-left px-4 py-2 text-sm hover:bg-gray-100">
//                         <i class="bx bx-edit"></i> Edit
//                     </button>
//                 </div>
//                 ` : ""
//             }
//         </div>
//     `;

//     messageContainer.appendChild(messageDiv);
//     setTimeout(() => {
//         messageContainer.scrollTo({
//             top: messageContainer.scrollHeight,
//             behavior: 'smooth'
//         });
//     }, 100);
// });
function scrollToBottom() {
    const messageContainer = document.getElementById("messageContainer");
    if (messageContainer) {
        setTimeout(() => {
            messageContainer.scrollTo({
                top: messageContainer.scrollHeight,
                behavior: "smooth",
            });
        }, 100);
    }
}

function cleanMessageCache() {
    const maxCacheAge = 30 * 60 * 1000;
    const now = Date.now();
    Object.keys(messageCache).forEach(key => {
        if (now - messageCache[key].timestamp > maxCacheAge) {
            delete messageCache[key];
        }
    });
}

// Run cleanup every 5 minutes
setInterval(cleanMessageCache, 5 * 60 * 1000);
document.getElementById("message").addEventListener("keypress", function (e) {
    if (e.key === "Enter") {
        sendMessage(
            parseInt(document.getElementById("receiverInput").value),
            parseInt(document.getElementById("userInput").value),
            replyToMessageId
        );
    }
});
function deleteConversation(userId1, userId2) {
    // Create and show modal
    const modalHtml = `
        <div id="deleteConversationModal" class="fixed inset-0 bg-gray-600 bg-opacity-50 overflow-y-auto h-full w-full flex items-center justify-center z-50">
            <div class="relative bg-white rounded-lg shadow-xl max-w-md mx-4 p-6">
                <div class="mb-4">
                    <h3 class="text-xl font-semibold text-gray-900 mb-2">Delete Conversation</h3>
                    <p class="text-gray-600">Are you sure you want to delete this conversation? This action cannot be undone.</p>
                </div>
                <div class="flex items-center justify-end gap-3">
                    <button id="cancelDeleteConversation" 
                            class="px-4 py-2 bg-gray-200 text-gray-800 rounded hover:bg-gray-300 transition-colors">
                        Cancel
                    </button>
                    <button id="confirmDeleteConversation" 
                            class="px-4 py-2 bg-red-500 text-white rounded hover:bg-red-600 transition-colors">
                        Delete
                    </button>
                </div>
            </div>
        </div>
    `;

    // Add modal to body
    document.body.insertAdjacentHTML('beforeend', modalHtml);

    const modal = document.getElementById('deleteConversationModal');
    const cancelBtn = document.getElementById('cancelDeleteConversation');
    const confirmBtn = document.getElementById('confirmDeleteConversation');

    // Handle cancel
    cancelBtn.onclick = () => {
        modal.remove();
    };

    // Handle confirm
    confirmBtn.onclick = () => {
        // Remove modal first
        modal.remove();

        // Proceed with deletion
        fetch(
            `https://localhost:9999/api/Chat/DeleteMessagesForUserAsync?userId1=${userId1}&userId2=${userId2}`,
            {
                method: "DELETE",
                credentials: "include",
                headers: {
                    "Content-Type": "application/json",
                },
            }
        )
        .then((response) => {
            console.log("Response status:", response.status);
            if (response.ok) {
                showNotification("Conversation deleted successfully", "success");
                location.reload();
            } else if (response.status === 401) {
                window.location.href = "/Auth/Login";
            } else {
                showNotification("Failed to delete conversation", "error");
            }
        })
        .catch((error) => {
            console.error("Error:", error);
            showNotification("Failed to connect to server", "error");
        });
    };

    // Close modal when clicking outside
    modal.onclick = (e) => {
        if (e.target === modal) {
            modal.remove();
        }
    };

    // Close modal on escape key
    document.addEventListener('keydown', function(e) {
        if (e.key === 'Escape' && modal) {
            modal.remove();
        }
    }, { once: true });
}

document.getElementById("message").addEventListener("input", function (e) {
    const maxLength = 100;
    if (this.value.length > maxLength) {
        this.value = this.value.slice(0, maxLength);
        showNotification("Message exceeds 100 characters", "error");
    }
});

function getStatusIcon(status) {
    if (status === 'edited') {
        return '<i class="bx bx-edit-alt text-white-400 text-2xl"></i>';
    }
    return '<i class="bx bx-check text-green-400 text-2xl"></i>'; // default 'sent' status
}

async function checkMicrophonePermission() {
    try {
        const permissionStatus = await navigator.permissions.query({
            name: "microphone",
        });
        return permissionStatus.state;
    } catch (error) {
        console.error("Error checking microphone permission:", error);
        return "prompt"; // Default to prompt if we can't check
    }
}

const iceServers = {
    iceServers: [
        {urls: "stun:stun.l.google.com:19302"},
        {urls: "stun:stun1.l.google.com:19302"},
    ],
};
// Thêm vào phần script hiện có
const audioCallHandler = {
    localStream: null,
    remoteStream: null,
    peerConnection: null,
    callTimer: null,
    timerInterval: null,
    isInitiator: false,
    isInCall: false,
    currentCallId: null,

    async startCall(receiverId) {
        try {
            if (this.isInCall) {
                showNotification("You are already in a call", "error");
                return;
            }
            console.log("Starting call with receiverId:", receiverId);
            this.isInitiator = true;
            this.isInCall = true;
            this.currentCallId = receiverId;
            const receiverIdNum = parseInt(receiverId, 10);
            if (isNaN(receiverIdNum)) {
                throw new Error("Invalid receiver ID!");
            }

            // Show call UI
            const callContainer = document.getElementById("audioCallContainer");
            const callStatus = document.getElementById("callStatus");

            if (!callContainer || !callStatus) {
                throw new Error("Không tìm thấy các phần tử UI!");
            }

            callContainer.classList.remove("hidden");
            callStatus.textContent = "In Progress...";

            // Get microphone access
            callStatus.textContent = "Connecting...";
            this.localStream = await navigator.mediaDevices.getUserMedia({
                audio: {
                    echoCancellation: true,
                    noiseSuppression: true,
                    autoGainControl: true,
                },
                video: false,
            });

            // Initialize WebRTC
            await this.initializePeerConnection();

            // Add local stream to peer connection
            this.localStream.getTracks().forEach((track) => {
                this.peerConnection.addTrack(track, this.localStream);
            });

            // Send call invitation via SignalR
            await connection.invoke("InitiateAudioCall", receiverIdNum);
            console.log("Call initiated successfully");

            callActions.innerHTML = `
    <button onclick="endCall('${receiverIdNum}')"
            class="px-6 py-2 bg-red-500 text-white rounded-full hover:bg-red-600">
        <i class="bx bx-phone-off"></i> End Call
    </button>
`;
        } catch (err) {
            console.error("Error in startCall:", err);
            this.endCall();
            showAlert(err.message || "Cannot initiate call.", "error");
        }
    },

    async initializePeerConnection() {
        this.peerConnection = new RTCPeerConnection(iceServers);

        // Handle remote stream
        this.peerConnection.ontrack = (event) => {
            console.log("Received remote stream");
            this.remoteStream = event.streams[0];
            this.playRemoteAudio();
        };

        // Handle ICE candidates
        this.peerConnection.onicecandidate = (event) => {
            if (event.candidate) {
                console.log("Sending ICE candidate");
                const targetUserId = this.isInitiator
                    ? parseInt(document.getElementById("receiverInput").value)
                    : parseInt(document.getElementById("userInput").value);

                connection
                    .invoke("SendIceCandidate", {
                        candidate: event.candidate.candidate,
                        sdpMid: event.candidate.sdpMid,
                        sdpMLineIndex: event.candidate.sdpMLineIndex,
                        targetUserId: targetUserId,
                    })
                    .catch((err) => {
                        console.error("Error sending ICE candidate:", err);
                        // Continue with call setup even if ICE candidate fails
                    });
            }
        };

        // Handle connection state changes
        this.peerConnection.onconnectionstatechange = () => {
            console.log("Connection state:", this.peerConnection.connectionState);
            if (this.peerConnection.connectionState === "connected") {
                this.startTimer();
            }
        };
    },

    async createOffer() {
        try {
            if (!this.peerConnection) {
                throw new Error("Peer connection not initialized");
            }

            const offer = await this.peerConnection.createOffer({
                offerToReceiveAudio: true,
            });

            await this.peerConnection.setLocalDescription(offer);

            console.log("Created and set local offer:", offer);

            await connection.invoke("SendOffer", {
                type: offer.type,
                sdp: offer.sdp,
            });
        } catch (err) {
            console.error("Error creating offer:", err);
            throw err; // Để có thể xử lý ở caller
        }
    },

    async handleOffer(offer) {
        try {
            console.log("Handling offer");
            await this.peerConnection.setRemoteDescription(
                new RTCSessionDescription(offer)
            );

            const answer = await this.peerConnection.createAnswer();
            await this.peerConnection.setLocalDescription(answer);

            console.log("Sending answer");
            await connection.invoke("SendAnswer", {
                type: answer.type,
                sdp: answer.sdp,
            });
        } catch (err) {
            console.error("Error handling offer:", err);
        }
    },

    async handleAnswer(answer) {
        try {
            console.log("Handling answer");
            await this.peerConnection.setRemoteDescription(
                new RTCSessionDescription(answer)
            );
        } catch (err) {
            console.error("Error handling answer:", err);
        }
    },

    async handleIceCandidate(candidate) {
        try {
            console.log("Adding ICE candidate");
            await this.peerConnection.addIceCandidate(new RTCIceCandidate(candidate));
        } catch (err) {
            console.error("Error adding ICE candidate:", err);
        }
    },

    playRemoteAudio() {
        // Create audio element for remote stream
        let remoteAudio = document.getElementById("remoteAudio");
        if (!remoteAudio) {
            remoteAudio = document.createElement("audio");
            remoteAudio.id = "remoteAudio";
            remoteAudio.autoplay = true;
            remoteAudio.style.display = "none";
            document.body.appendChild(remoteAudio);
        }

        if (this.remoteStream) {
            remoteAudio.srcObject = this.remoteStream;
            remoteAudio.play().catch((err) => {
                console.error("Error playing remote audio:", err);
            });
        }
    },

    startTimer() {
        let seconds = 0;
        const timerDisplay = document.getElementById("callTimer");
        timerDisplay.classList.remove("hidden");

        this.timerInterval = setInterval(() => {
            seconds++;
            const minutes = Math.floor(seconds / 60);
            const remainingSeconds = seconds % 60;
            timerDisplay.textContent = `${minutes
                .toString()
                .padStart(2, "0")}:${remainingSeconds.toString().padStart(2, "0")}`;
        }, 1000);
    },
    toggleMute() {
        if (this.localStream) {
            const audioTrack = this.localStream.getAudioTracks()[0];
            if (audioTrack) {
                audioTrack.enabled = !audioTrack.enabled;
                return !audioTrack.enabled; // true nếu bị mute
            }
        }
        return null;
    },

    endCall() {
        const ringtone = document.getElementById("ringtone");
        if (ringtone) {
            ringtone.pause();
            ringtone.currentTime = 0;
        }
        // Stop all tracks
        if (this.localStream) {
            this.localStream.getTracks().forEach((track) => track.stop());
            this.localStream = null;
        }

        // Close peer connection
        if (this.peerConnection) {
            this.peerConnection.close();
            this.peerConnection = null;
        }

        // Stop timer
        if (this.timerInterval) {
            clearInterval(this.timerInterval);
            this.timerInterval = null;
        }

        // Remove remote audio element
        const remoteAudio = document.getElementById("remoteAudio");
        if (remoteAudio) {
            remoteAudio.remove();
        }

        // Hide UI
        const callContainer = document.getElementById("audioCallContainer");
        const timerDisplay = document.getElementById("callTimer");

        if (callContainer) callContainer.classList.add("hidden");
        if (timerDisplay) timerDisplay.classList.add("hidden");

        this.remoteStream = null;
        this.isInitiator = false;
        this.isInCall = false;
        this.currentCallId = null;
    },
};

function endCall(otherUserId) {
    if (otherUserId) {
        connection
            .invoke("EndCall", otherUserId.toString())
            .catch((err) => console.error("Error ending call:", err));
    }
    audioCallHandler.endCall();
}

// Thêm các hàm xử lý
function startAudioCall(receiverId) {
    if (!receiverId || isNaN(parseInt(receiverId, 10))) {
        showAlert("Not a valid receiver ID!", "error");
        return;
    }
    audioCallHandler.startCall(parseInt(receiverId, 10));
}

function endCall() {
    audioCallHandler.endCall();
}

// Thêm xử lý sự kiện SignalR
connection.on("IncomingAudioCall", async (callerId, callerName) => {
    console.log("Incoming call from:", callerId, callerName);
    if (audioCallHandler.isInCall) {
        await connection.invoke("EndCall", callerId.toString());
        return;
    }
    const callContainer = document.getElementById("audioCallContainer");
    const callStatus = document.getElementById("callStatus");
    const callerNameEl = document.getElementById("callerName");
    const callActions = document.getElementById("callActions");

    // Show call UI
    callContainer.classList.remove("hidden");
    callStatus.textContent = "Incoming call...";
    callerNameEl.textContent = callerName;
    //ring ring
    if (ringtone) {
        try {
            await ringtone.play();
        } catch (err) {
            console.warn("Cannot play ringtone automatically:", err);
        }
    }
    showNotification("Incoming call from " + callerName, "info");
    // Set call actions
    callActions.innerHTML = `
        <button onclick="acceptCall(${callerId})" 
                class="px-6 py-2 bg-green-500 text-white rounded-full hover:bg-green-600">
            <i class="bx bx-phone"></i> 
        </button>
        <button onclick="rejectCall(${callerId})"
                class="px-6 py-2 bg-red-500 text-white rounded-full hover:bg-red-600">
            <i class="bx bx-phone-off"></i>
        </button>
    `;
});

async function acceptCall(callerId) {
    try {
        const ringtone = document.getElementById("ringtone");
        if (ringtone) {
            ringtone.pause();
            ringtone.currentTime = 0;
        }
        console.log("Accepting call from:", callerId, "type:", typeof callerId);

        const callerIdString = callerId.toString();
        console.log("Converted callerId:", callerIdString);

        // Check SignalR connection
        if (connection.state !== signalR.HubConnectionState.Connected) {
            throw new Error("SignalR connection lost!");
        }

        console.log("SignalR connection state:", connection.state);

        // Request microphone access
        console.log("Requesting microphone access...");
        audioCallHandler.localStream = await navigator.mediaDevices.getUserMedia({
            audio: {
                echoCancellation: true,
                noiseSuppression: true,
                autoGainControl: true,
            },
            video: false,
        });
        console.log("Microphone access granted");

        // Initialize WebRTC
        console.log("Initializing WebRTC...");
        await audioCallHandler.initializePeerConnection();
        console.log("WebRTC initialized");

        // Add local stream to peer connection
        audioCallHandler.localStream.getTracks().forEach((track) => {
            audioCallHandler.peerConnection.addTrack(
                track,
                audioCallHandler.localStream
            );
        });
        console.log("Local stream added to peer connection");

        // Accept the call
        console.log("Invoking AcceptAudioCall with:", callerIdString);
        await connection.invoke("AcceptAudioCall", callerIdString);
        console.log("AcceptAudioCall invoked successfully");
        // Cập nhật UI
        const callStatus = document.getElementById("callStatus");
        const callActions = document.getElementById("callActions");
        callStatus.textContent = "Connecting...";

        // Thêm nút điều khiển
        callActions.innerHTML = `
            <button onclick="toggleMute()" id="muteButton" 
                    class="px-6 py-2 bg-gray-500 text-white rounded-full">
                <i class="bx bx-microphone"></i> 
            </button>
            <button onclick="endCall('${callerId}')"
                    class="px-6 py-2 bg-red-500 text-white rounded-full">
                <i class="bx bx-phone-off"></i>
            </button>
        `;
    } catch (err) {
        console.error("Error accepting call:", err);
        console.error("Error name:", err.name);
        console.error("Error message:", err.message);
        console.error("Error stack:", err.stack);
        showAlert("Cannot accept call: " + err.message, "error");
        endCall(callerId);
    }
}

function rejectCall(callerId) {
    const ringtone = document.getElementById("ringtone");
    if (ringtone) {
        ringtone.pause();
        ringtone.currentTime = 0;
    }
    connection
        .invoke("EndCall", callerId.toString())
        .catch((err) => console.error("Error rejecting call:", err));
    audioCallHandler.endCall();
}

connection.on("CallAccepted", async (receiverId) => {
    console.log("Call accepted by:", receiverId);

    const callStatus = document.getElementById("callStatus");
    const callActions = document.getElementById("callActions");

    callStatus.textContent = "Connecting...";

    // Create offer since we are the initiator
    if (audioCallHandler.isInitiator) {
        await audioCallHandler.createOffer();
    }

    callActions.innerHTML = `
        <button onclick="toggleMute()" id="muteButton"
                class="px-6 py-2 bg-gray-500 text-white rounded-full hover:bg-gray-600">
            <i class="bx bx-microphone"></i>
        </button>
        <button onclick="endCall('${receiverId}')"
                class="px-6 py-2 bg-red-500 text-white rounded-full hover:bg-red-600">
            <i class="bx bx-phone-off"></i>
        </button>
    `;
});
connection.on("ReceiveOffer", async (offer) => {
    console.log("Received offer");
    await audioCallHandler.handleOffer(offer);

    const callStatus = document.getElementById("callStatus");
    callStatus.textContent = "In Call...";
});

connection.on("ReceiveAnswer", async (answer) => {
    console.log("Received answer");
    await audioCallHandler.handleAnswer(answer);

    const callStatus = document.getElementById("callStatus");
    callStatus.textContent = "In Call...";
});

connection.on("ReceiveIceCandidate", async (candidate) => {
    console.log("Received ICE candidate");
    await audioCallHandler.handleIceCandidate(candidate);
});
connection.on("CallRejected", (reason) => {
    showAlert(reason || "Call was rejected", "error");
    audioCallHandler.endCall();
});

connection.on("CallEnded", () => {
    audioCallHandler.endCall();
});

function startAudioCall(receiverId) {
    if (!receiverId) {
        showAlert("Not a valid receiver ID!", "error");
        return;
    }
    audioCallHandler.startCall(receiverId);
}

function toggleMute() {
    const isMuted = audioCallHandler.toggleMute();
    console.log("Mute toggled:", isMuted);

    const muteButton = document.getElementById("muteButton");

    if (muteButton) {
        // Chỉ thay đổi biểu tượng, không đổi màu nền
        const icon = muteButton.querySelector("i");
        if (icon) {
            icon.className = isMuted ? "bx bx-microphone-off" : "bx bx-microphone";
        }
    }
}

// Cập nhật function endCall
function endCall(otherUserId) {
    if (otherUserId) {
        connection
            .invoke("EndCall", otherUserId.toString())
            .catch((err) => console.error("Error ending call:", err));
    }
    audioCallHandler.endCall();
}

function startAudioCall(receiverId) {
    if (!receiverId) {
        showAlert("Not a valid receiver ID!", "error");
        return;
    }
    audioCallHandler.startCall(receiverId);
}

document.addEventListener(
    "click",
    () => {
        const ringtone = document.getElementById("ringtone");
        if (ringtone) {
            // Phát thử trong im lặng (sẽ được phép sau tương tác)
            ringtone.muted = true;
            ringtone
                .play()
                .then(() => {
                    ringtone.pause();
                    ringtone.currentTime = 0;
                    ringtone.muted = false;
                    console.log("Audio activated after interaction.");
                })
                .catch((err) => {
                    console.warn("Cannot activate audio:", err);
                });
        }
    },
    {once: true}
);
// Gọi SignalR khi user nhấn like/unlike
document.addEventListener("click", function (e) {
    if (e.target.closest(".like-message-btn")) {
        const btn = e.target.closest(".like-message-btn");
        const messageId = btn.getAttribute("data-message-id");
        if (!messageId || isNaN(Number(messageId))) {
            console.error("Không tìm thấy messageId hợp lệ:", messageId);
            return;
        }
        // Lấy trạng thái hiện tại
        const isLiked = btn.getAttribute("data-liked") === "true";
        // Gửi đúng hàm lên server
        const method = isLiked ? "UnlikeMessage" : "LikeMessage";
        connection
            .invoke(method, Number(messageId))
            .then(() => {
                console.log(
                    `${isLiked ? "Đã bỏ thích" : "Đã thích"} tin nhắn với ID:`,
                    messageId
                );
            })
            .catch((err) => {
                console.error(`${method} failed:`, err);
            });
    }
});
// Nhận realtime
connection.on("MessageLiked", function (messageId, isLiked) {
    const btn = document.querySelector(
        `.like-message-btn[data-message-id='${messageId}']`
    );
    if (btn) {
        btn.setAttribute("data-liked", isLiked);
        const icon = btn.querySelector("i");
        if (icon) icon.style.color = isLiked ? "red" : "#9ca3af";
    }
});
