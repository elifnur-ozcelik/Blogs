// The page that is shown depends on the address:
//   #home   #login   #write   #tags   #blog/1   #edit/1
//   #tag/1 (blogs with a tag)   #user/1 (blogs of a user)   #search/cats

const page = document.getElementById("page");

// ---------- helpers ----------

// Creates an HTML element. Text is always added as text, not as HTML,
// so nobody can put code in a blog.
function el(tag, props, ...children) {
    const element = Object.assign(document.createElement(tag), props);
    element.append(...children);
    return element;
}

function link(address, text) {
    return el("a", { href: address }, text);
}

function canChange(blog) {
    const user = getUser();
    return user && (user.isAdmin || user.id === blog.userId);
}

// Runs an action (save, delete...) and shows the error if it fails.
async function run(action) {
    page.querySelector(".error")?.remove();
    try {
        await action();
    } catch (error) {
        page.prepend(el("p", { className: "error" }, error.message));
    }
}

function form(buttonText, action, ...fields) {
    return el("form", {
        className: "box",
        onsubmit(event) {
            event.preventDefault();
            run(action);
        }
    }, ...fields, el("button", {}, buttonText));
}

// ---------- around the page ----------

function showTopLinks() {
    document.getElementById("topLinks").replaceChildren(
        link("#home", "Home"),
        getUser() ? link("#logout", "Log Out") : link("#login", "Log In"));
}

function showLeft() {
    const user = getUser();
    const links = [link("#home", "News Feed")];
    if (user) {
        links.push(link(`#user/${user.id}`, "My Blogs"), link("#write", "Write a Blog"));
        if (user.isAdmin) links.push(link("#tags", "Manage Tags"));
    }
    for (const item of links) {
        if (item.hash === (location.hash || "#home")) item.className = "selected";
    }

    const left = document.getElementById("left");
    left.replaceChildren(el("div", { className: "menu" }, ...links));
    if (user) left.prepend(el("div", { className: "me" }, picture(), link(`#user/${user.id}`, user.name)));
}

async function showRight() {
    const tags = await api.getTags().catch(() => []); // the page itself shows the error
    document.getElementById("right").replaceChildren(
        el("h3", {}, "Tags"),
        ...(tags.length ? tags.map(tag => link(`#tag/${tag.id}`, tag.name)) : ["No tags yet."]));
}

// ---------- pages ----------

function picture() {
    return el("img", { className: "picture", src: "person.svg", alt: "" });
}

// "December 26 at 3:39 PM"
function formatDate(date) {
    return new Date(date).toLocaleString("en-US", { month: "long", day: "numeric", hour: "numeric", minute: "2-digit" });
}

// One blog in the news feed. Long blogs are cut if isShort is true.
function blogPost(blog, isShort) {
    const content = el("div", { className: "content" }, blog.content);
    if (isShort && blog.content.length > 300) {
        content.replaceChildren(blog.content.slice(0, 300) + "... ", link(`#blog/${blog.id}`, "See More"));
    }

    const info = el("div", { className: "info" }, `${formatDate(blog.publishDate)} · Rating: ${blog.rating}/5`);
    for (const tag of blog.tagsR) info.append(" · ", link(`#tag/${tag.id}`, tag.name));
    if (canChange(blog)) {
        const remove = async () => {
            if (!confirm(`Delete "${blog.title}"?`)) return;
            await api.deleteBlog(blog.id);
            if (location.hash.startsWith("#blog/")) location.hash = "#home";
            else await show();
        };
        info.append(" · ", link(`#edit/${blog.id}`, "Edit"), " · ", el("a", {
            href: "#", onclick(event) {
                event.preventDefault();
                run(remove);
            }
        }, "Delete"));
    }

    return el("div", { className: "blog" }, picture(),
        el("div", {},
            el("a", { className: "author", href: `#user/${blog.userId}` }, blog.userName),
            el("a", { className: "title", href: `#blog/${blog.id}` }, blog.title),
            content, info));
}

// Shows the blogs with the newest first.
function blogList(title, blogs) {
    blogs.sort((a, b) => b.publishDate.localeCompare(a.publishDate));
    return [el("h2", {}, title), ...(blogs.length ? blogs.map(blog => blogPost(blog, true)) : ["No blogs to show."])];
}

async function showHome() {
    const content = blogList("News Feed", await api.getBlogs());
    if (getUser()) {
        content.splice(1, 0, el("a", { className: "mind", href: "#write" }, "What's on your mind?"));
    }
    return content;
}

async function showTag(id) {
    const tag = (await api.getTags()).find(t => t.id === Number(id));
    const blogs = (await api.getBlogs()).filter(blog => blog.tagsR.some(t => t.id === Number(id)));
    return blogList(tag ? `Blogs about ${tag.name}` : "This tag doesn't exist", blogs);
}

async function showUser(id) {
    const blogs = (await api.getBlogs()).filter(blog => blog.userId === Number(id));
    const isMe = getUser()?.id === Number(id);
    return blogList(isMe ? "My Blogs" : `${blogs[0]?.userName ?? "This user"}'s Blogs`, blogs);
}

async function showSearch(text) {
    text = decodeURIComponent(text);
    const blogs = (await api.getBlogs()).filter(blog =>
        `${blog.title} ${blog.content} ${blog.userName}`.toLowerCase().includes(text.toLowerCase()));
    return blogList(`Search results for "${text}"`, blogs);
}

async function showBlog(id) {
    const blog = await api.getBlog(id);
    return blog ? [blogPost(blog, false)] : ["This blog doesn't exist."];
}

function showLogin() {
    const userName = el("input", { type: "text", required: true, autocomplete: "username" });
    const password = el("input", { type: "password", required: true, autocomplete: "current-password" });

    const login = async () => {
        await api.login(userName.value, password.value);
        location.hash = "#home";
    };
    return [
        el("h2", {}, "Log In"),
        form("Log In", login, el("label", {}, "Username:", userName), el("label", {}, "Password:", password))
    ];
}

// Used for both writing a new blog and editing an old one.
async function showBlogForm(id) {
    if (!getUser()) return showLogin();

    const tags = await api.getTags();
    const blog = id ? await api.getBlog(id) : null;
    if (id && !blog) return ["This blog doesn't exist."];
    if (blog && !canChange(blog)) return ["You can only edit your own blogs."];

    const title = el("input", { type: "text", required: true, maxLength: 150, value: blog?.title ?? "" });
    const content = el("textarea", { required: true, maxLength: 2500, rows: 12, value: blog?.content ?? "" });
    const rating = el("select", {}, ...[0, 1, 2, 3, 4, 5].map(number => el("option", {}, number)));
    rating.value = Math.round(blog?.rating ?? 5);
    const checks = tags.map(tag => el("input", {
        type: "checkbox", value: tag.id, checked: blog?.tagsR.some(t => t.id === tag.id) ?? false
    }));

    const save = async () => {
        const data = {
            id: Number(id ?? 0),
            title: title.value.trim(),
            content: content.value.trim(),
            rating: Number(rating.value),
            tagIds: checks.filter(check => check.checked).map(check => Number(check.value))
        };
        if (!data.title || !data.content) throw new Error("Title and content can't be empty.");

        const result = blog ? await api.updateBlog(data) : await api.addBlog(data);
        location.hash = `#blog/${result.id}`;
    };
    return [
        el("h2", {}, blog ? "Edit Blog" : "Write a Blog"),
        form(blog ? "Save" : "Share", save,
            el("label", {}, "Title:", title),
            el("label", {}, "What's on your mind?", content),
            el("label", {}, "Rating: ", rating),
            el("div", {}, "Tags (optional): ", ...tags.map((tag, i) => el("label", { className: "check" }, checks[i], " " + tag.name))))
    ];
}

async function showTags() {
    if (!getUser()?.isAdmin) return ["Only admins can change tags."];

    const rows = (await api.getTags()).map(tag => {
        const name = el("input", { type: "text", required: true, maxLength: 25, value: tag.name, ariaLabel: "Tag name" });
        const save = async () => {
            await api.updateTag(tag.id, name.value.trim());
            await show();
        };
        const remove = async () => {
            if (!confirm(`Delete the tag "${tag.name}"? It will be removed from all blogs.`)) return;
            await api.deleteTag(tag.id);
            await show();
        };
        const row = form("Save", save, name);
        row.className = "tag-row";
        row.append(el("button", { type: "button", className: "grey", onclick: () => run(remove) }, "Delete"));
        return row;
    });

    const newName = el("input", { type: "text", required: true, maxLength: 25, placeholder: "New tag", ariaLabel: "New tag" });
    const add = form("Add", async () => {
        await api.addTag(newName.value.trim());
        await show();
    }, newName);
    add.className = "tag-row";

    return [el("h2", {}, "Manage Tags"), ...rows, add];
}

function doLogout() {
    logout();
    location.hash = "#home";
    return [];
}

// ---------- showing the right page ----------

const pages = {
    home: showHome,
    tag: showTag,
    user: showUser,
    search: showSearch,
    blog: showBlog,
    login: showLogin,
    logout: doLogout,
    write: () => showBlogForm(),
    edit: showBlogForm,
    tags: showTags
};

async function show() {
    const address = location.hash;
    const [name, value] = address.slice(1).split("/");
    let content;
    try {
        content = await (pages[name] ?? showHome)(value);
    } catch (error) {
        content = [el("p", { className: "error" }, error.message)];
    }
    if (address !== location.hash) return; // the user already went to another page

    page.replaceChildren(...content);
    showTopLinks();
    showLeft();
    showRight();
}

document.getElementById("search").addEventListener("submit", event => {
    event.preventDefault();
    const text = event.target.querySelector("input").value.trim();
    if (text) location.hash = `#search/${encodeURIComponent(text)}`;
});

window.addEventListener("hashchange", () => {
    window.scrollTo(0, 0);
    show();
});
show();
