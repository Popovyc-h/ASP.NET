const form = document.getElementById("reminder-form");
const textInput = document.getElementById("reminder-text");
const secondsInput = document.getElementById("reminder-seconds");
const remindersList = document.getElementById("reminders");
const userId = 1;

function renderReminders(items) {
    if (!remindersList) return;
    remindersList.textContent = "";

    for (const item of items) {
        const li = document.createElement("li");
        li.textContent = `${item.text} — ${item.status}`;
        remindersList.appendChild(li);
    }
}

async function loadReminders() {
    const res = await fetch(`/reminders?userId=${userId}`);
    if (!res.ok) return;
    const data = await res.json();
    renderReminders(data);
}

if (form) {
    form.addEventListener("submit", async (e) => {
        e.preventDefault();

        const res = await fetch("/reminders", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                userId: userId,
                text: textInput ? textInput.value : "",
                inSeconds: secondsInput ? Number(secondsInput.value) : 10
            })
        });

        if (res.ok) {
            if (textInput) textInput.value = "";
            await loadReminders();
        }
    });
}

loadReminders();
setInterval(loadReminders, 2000);