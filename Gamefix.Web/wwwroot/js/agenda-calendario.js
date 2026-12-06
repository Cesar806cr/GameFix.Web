"use strict";

document.addEventListener("DOMContentLoaded", () => {
    const calendarElement = document.getElementById("agendaCalendar");
    if (!calendarElement) return;

    const errorElement = document.getElementById("calendarLoadError");
    const branchFilter = document.getElementById("calendarBranchFilter");

    if (typeof FullCalendar === "undefined") {
        mostrarError(calendarElement.dataset.loadError);
        return;
    }

    const calendar = new FullCalendar.Calendar(calendarElement, {
        initialView: "timeGridWeek",
        locale: calendarElement.dataset.locale,
        height: "auto",
        nowIndicator: true,
        scrollTime: "08:00:00",
        expandRows: true,
        headerToolbar: {
            left: "prev,next today",
            center: "title",
            right: "dayGridMonth,timeGridWeek,timeGridDay"
        },
        buttonText: {
            today: calendarElement.dataset.today,
            month: calendarElement.dataset.month,
            week: calendarElement.dataset.week,
            day: calendarElement.dataset.day
        },
        events: async (info, successCallback, failureCallback) => {
            const url = new URL(
                calendarElement.dataset.eventsUrl,
                window.location.origin
            );
            url.searchParams.set("start", info.startStr.slice(0, 10));
            url.searchParams.set("end", info.endStr.slice(0, 10));

            if (branchFilter?.value) {
                url.searchParams.set("sucursalId", branchFilter.value);
            }

            try {
                const response = await fetch(url, {
                    headers: { Accept: "application/json" }
                });
                const events = await response.json();

                if (!response.ok) {
                    throw new Error(events.message || response.statusText);
                }

                if (!Array.isArray(events)) {
                    throw new Error(calendarElement.dataset.loadError);
                }

                errorElement.classList.add("d-none");
                successCallback(events);
            } catch (error) {
                mostrarError(error.message);
                failureCallback(error);
            }
        },
        eventDidMount: info => {
            const details = info.event.extendedProps;
            const description = [
                details.sucursal && `${calendarElement.dataset.branch}: ${details.sucursal}`,
                details.cliente && `${calendarElement.dataset.client}: ${details.cliente}`,
                details.servicio && `${calendarElement.dataset.service}: ${details.servicio}`,
                details.estado && `${calendarElement.dataset.status}: ${details.estado}`,
                details.motivo && `${calendarElement.dataset.reason}: ${details.motivo}`
            ].filter(Boolean);

            info.el.title = description.join(" | ") || info.event.title;
        }
    });

    calendar.render();

    branchFilter?.addEventListener("change", () => {
        const url = new URL(window.location.href);
        if (branchFilter.value) {
            url.searchParams.set("sucursalId", branchFilter.value);
        } else {
            url.searchParams.delete("sucursalId");
        }
        window.history.replaceState({}, "", url);
        calendar.refetchEvents();
    });

    function mostrarError(message) {
        errorElement.textContent = message || calendarElement.dataset.loadError;
        errorElement.classList.remove("d-none");
    }
});
