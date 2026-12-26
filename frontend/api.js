// Everything about talking to the backend is in this file.
// All requests go to the gateway, which forwards them to Blogs.API.
const API_URL = "http://localhost:5147/api";

// ---------- login information ----------
// The JWT and refresh token are kept until the browser tab is closed.

function getTokens() {
    return JSON.parse(sessionStorage.getItem("tokens"));
}

function saveTokens(tokens) {
    sessionStorage.setItem("tokens", JSON.stringify(tokens));
}

function logout() {
    sessionStorage.removeItem("tokens");
}

// Reads the user's id, name and roles from the JWT.
function getUser() {
    const tokens = getTokens();
    if (!tokens) return null;

    // a JWT has 3 parts separated by dots, the claims are in the second one
    const part = tokens.jwt.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
    const bytes = Uint8Array.from(atob(part), c => c.charCodeAt(0));
    const claims = JSON.parse(new TextDecoder().decode(bytes));

    const find = ending => claims[Object.keys(claims).find(key => key.endsWith(ending))];
    const roles = [].concat(find("/role") ?? []);

    return {
        id: Number(claims.Id),
        name: find("/name"),
        isAdmin: roles.includes("Admin")
    };
}

// ---------- requests ----------

// Sends a request, and gets a new JWT with the refresh token if the old one expired.
async function send(method, path, body) {
    let response = await request(method, path, body);

    if (response.status === 401 && getTokens()) {
        if (await refreshLogin()) {
            response = await request(method, path, body);
        } else {
            logout();
            throw new Error("your login expired, please log in again");
        }
    }

    return readResponse(response);
}

async function request(method, path, body) {
    const headers = {};
    const tokens = getTokens();
    if (tokens) headers["Authorization"] = tokens.jwt; // already starts with "Bearer "
    if (body) headers["Content-Type"] = "application/json";

    try {
        return await fetch(API_URL + path, {
            method,
            headers,
            body: body ? JSON.stringify(body) : undefined
        });
    } catch {
        throw new Error("can't reach the gateway. are Gateway.API and Blogs.API running?");
    }
}

// If several requests expire together, they all wait for the same refresh.
let refreshing = null;

function refreshLogin() {
    refreshing ??= request("POST", "/refreshtoken", getTokens())
        .then(async response => {
            if (!response.ok) return false;
            saveTokens(await response.json());
            return true;
        })
        .finally(() => refreshing = null);
    return refreshing;
}

// Returns the data, or throws an error with the message of the backend.
async function readResponse(response) {
    const text = await response.text();
    let data = null;
    try {
        data = text ? JSON.parse(text) : null;
    } catch {
        data = text; // some responses are plain text
    }

    if (response.ok) return data;

    if (response.status === 401) throw new Error("you need to log in first");
    if (response.status === 403) throw new Error("only admins can do that");
    if (response.status === 502) throw new Error("the gateway is running, but Blogs.API isn't");
    if (typeof data === "string" && data) throw new Error(data);
    if (data?.errors) throw new Error(Object.values(data.errors).flat().join(" "));
    throw new Error(data?.message || "something went wrong");
}

// ---------- endpoints ----------

const api = {
    async login(userName, password) {
        logout();
        saveTokens(await send("POST", "/token", { userName, password }));
    },

    // the backend returns nothing (204) instead of an empty list
    getBlogs: async () => (await send("GET", "/blogs")) ?? [],
    getBlog: id => send("GET", `/blogs/${id}`),
    addBlog: blog => send("POST", "/blogs", blog),
    updateBlog: blog => send("PUT", "/blogs", blog),
    deleteBlog: id => send("DELETE", `/blogs/${id}`),

    getTags: async () => (await send("GET", "/tags")) ?? [],
    addTag: name => send("POST", "/tags", { name }),
    updateTag: (id, name) => send("PUT", "/tags", { id, name }),
    deleteTag: id => send("DELETE", `/tags/${id}`)
};
