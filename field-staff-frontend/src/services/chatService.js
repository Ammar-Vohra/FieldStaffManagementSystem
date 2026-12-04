import api from "./api"

const sendMessage = async (conversationId, message) => {
    const response = await api.post(`/Chat`, {
        "ConversationId": conversationId,
        "Message": message
    });

    return response.data;
} 


const createConversation = async() => {
    const response = await api.post(`/Chat/conversations`);
    return response.data;
}

const getConversationDetails = async(conversationId) => {
    const response = await api.get(`/Chat/conversations/${conversationId}`);
    return response.data;
}

const getConversations = async() => {
    const response = await api.get(`/Chat/conversations`);
    return response.data;
}


// const sendMessageStream = (message, history = []) => {
//     return fetch(`${api.defaults.baseURL}/Chat/stream`, {
//         method: "POST",
//         headers: {
//             "Content-Type": "application/json",
//             "Accept": "text/event-stream",
//             Authorization: `Bearer ${localStorage.getItem("token")}`
//         },
//         body: JSON.stringify({
//             Message: message,
//             History: history
//         })
//     });
// };

const chatService = {
    sendMessage,
    // sendMessageStream
    createConversation,
    getConversationDetails,
    getConversations
}

export default chatService;