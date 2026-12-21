"use strict";

const get = id => document.getElementById(id);
const { title, observations, claims, history: steps } = JSON.parse(get("data").textContent);
const observation = id => observations.find(o => o.id === id);
const claim = id => claims.find(c => c.id === id);
const icon = name => `<svg class="icon" aria-hidden="true"><use href="#${name}"/></svg>`;
const escapeHtml = value => value.replaceAll("&", "&amp;").replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;").replaceAll('"', "&quot;");

let index = steps.length - 1;
let timer;
let view = "bulletins";
get("title").textContent = title;
document.title = title + " · Agent Claim Retraction";

function showView(name) {
    view = name;
    for (const button of document.querySelectorAll("[data-view]")) {
        const selected = button.dataset.view === name;
        button.setAttribute("aria-pressed", selected);
        get(button.dataset.view).hidden = !selected;
    }
}

for (const button of document.querySelectorAll("[data-view]")) {
    button.onclick = () => showView(button.dataset.view);
}

steps.forEach(({ event }, i) => {
    const button = document.createElement("button");
    const withdrawn = event.type === "withdraw";
    button.className = withdrawn ? "withdraw" : "";
    button.title = `Event ${i + 1} · ${withdrawn ? "Withdraw" : "Observe"} ${event.observationId}`;
    button.setAttribute("aria-label", button.title);
    button.innerHTML = icon(withdrawn ? "minus" : "plus") + escapeHtml(event.observationId);
    button.onclick = () => go(i);
    get("timeline").append(button);
});

function eventSummary(step) {
    const { event, reviews, activeObservations } = step;
    const fact = observation(event.observationId);
    const withdrawn = event.type === "withdraw";
    const count = status => reviews.filter(r => r.status === status).length;
    const results = ["Published", "Retained", "Retracted"].filter(count)
        .map(status => `<span class="${status}"><b>${icon(status === "Retracted" ? "minus" : status === "Retained" ? "check" : "plus")}</b>${count(status)} ${status.toLowerCase()}</span>`);
    get("metrics").innerHTML = `<span>${icon("eye")}${activeObservations.length} of ${observations.length} observations active</span>` + results.join("");
    get("position").textContent = `Event ${index + 1} of ${steps.length}`;
    [...get("timeline").children].forEach((button, i) => {
        button.setAttribute("aria-current", i === index ? "step" : "false");
        button.classList.toggle("future", i > index);
    });
    get("observer").innerHTML = `<strong>Observer</strong> ${withdrawn ? "withdrew" : "recorded"}
        <b class="tag ${withdrawn ? "Retracted" : ""}">${escapeHtml(fact.id)}</b>
        <p>${escapeHtml(withdrawn ? event.reason : fact.text)}</p>`;
    const independent = reviews.find(r => r.status === "Retained" &&
        r.decision.sets.some(s => s.missing.includes(fact.id)));
    const detail = independent ? independent.explanation :
        withdrawn ? "Claims without a complete support set leave the bulletin." : "Source of the new evidence — " + fact.source;
    get("writer").innerHTML = `<strong>Writer</strong> ${withdrawn ? "kept" : "included"}
        ${step.publishedIds.length} of ${claims.length} claims
        <p>${independent ? escapeHtml(independent.decision.claimId) + " · " : ""}${escapeHtml(detail)}</p>`;
}

function bulletin(label, ids, step, original) {
    const lines = ids.map(id => {
        const { status } = step.reviews.find(r => r.decision.claimId === id);
        const marker = original && status !== "Retracted" ? "" :
            icon(status === "Retracted" ? "minus" : status === "Retained" ? "check" : "plus");
        return `<li class="${original && status !== "Retracted" ? "" : status}">
            <span class="tag">${escapeHtml(id)}</span><span>${escapeHtml(claim(id).text)}</span>
            ${marker ? `<span class="mark" role="img" aria-label="${status}">${marker}</span>` : ""}
        </li>`;
    });
    return `<article class="panel sheet">
        <div class="heading"><h2>${label}</h2><span>${ids.length} ${ids.length === 1 ? "claim" : "claims"}</span></div>
        ${ids.length ? `<ul>${lines.join("")}</ul>` : '<p class="empty">No claims published yet.</p>'}
    </article>`;
}

function decisionLog(step) {
    // Keep the same claims expanded while stepping through the evidence.
    const expanded = [...get("log").querySelectorAll("details")].map(row => row.open);
    const rows = step.reviews.map(({ decision, status, explanation }, i) => {
        const sets = decision.sets.map(set => {
            const members = set.required.map(id => {
                const missing = set.missing.includes(id);
                return `<span class="${missing ? "missing" : ""}"><b>${escapeHtml(id)}</b> ${escapeHtml(observation(id).text)}
                    <small>${escapeHtml(observation(id).source)} · ${!missing ? "Active" :
                    Object.hasOwn(step.withdrawals, id) ? "Withdrawn" : "Awaiting observation"}</small></span>`;
            });
            return `<div class="set"><b>${set.isComplete ? "Complete" : "Incomplete"}</b>
                ${members.join("<em>AND</em>")}</div>`;
        });
        return `<details${expanded[i] ? " open" : ""}><summary>
            <span class="tag">${escapeHtml(decision.claimId)}</span>
            <span>${escapeHtml(claim(decision.claimId).text)}</span>
            <strong class="${status}">${status}</strong>${icon("next")}
            </summary>
            <div class="reason"><p>${escapeHtml(explanation)}</p>
            <div class="sets">${sets.join("<em>OR</em>")}</div></div>
        </details>`;
    });
    get("log").innerHTML = `<div class="heading"><h2>Decision log</h2><span>Event ${index + 1}</span></div>` + rows.join("");
}

function render() {
    const step = steps[index];
    const changing = step.event.type === "withdraw";
    eventSummary(step);
    get("bulletins").innerHTML =
        bulletin(changing ? "Original bulletin" : "Previous bulletin", steps[index - 1]?.publishedIds ?? [], step, true) +
        bulletin(changing ? "Revised bulletin" : "Current bulletin", step.publishedIds, step, false);
    decisionLog(step);
    [...get("diagrams").children].forEach((map, i) => map.toggleAttribute("hidden", i !== index));
    get("prev").disabled = index === 0;
    get("forward").disabled = index === steps.length - 1;
    get("play").innerHTML = timer ? icon("pause") + "Pause" :
        index === steps.length - 1 ? icon("replay") + "Replay" : icon("next") + "Play";
}

function pause() {
    clearInterval(timer);
    timer = undefined;
}

function go(i) {
    pause();
    index = i;
    render();
}

get("prev").onclick = () => go(index - 1);
get("forward").onclick = () => go(index + 1);
get("play").onclick = () => {
    if (timer) {
        pause();
    } else {
        if (index === steps.length - 1) index = 0;
        timer = setInterval(() => {
            if (index < steps.length - 1) index++;
            if (index === steps.length - 1) pause();
            render();
        }, 3000);
    }
    render();
};

showView(view);
render();
