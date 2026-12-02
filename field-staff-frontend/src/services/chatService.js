import api from "./api"

const sendMessage = async (message, history = []) => {
    const response = await api.post("/Chat", {
        "Message": message,
        "History": history

    });

    return response.data;
} 


const sendMessageStream = (message, history = []) => {
    return fetch(`${api.defaults.baseURL}/Chat/stream`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            "Accept": "text/event-stream",
            Authorization: `Bearer ${localStorage.getItem("token")}`
        },
        body: JSON.stringify({
            Message: message,
            History: history
        })
    });
};

const chatService = {
    sendMessage,
    sendMessageStream
}

export default chatService;