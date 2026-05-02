// ==================== GLOBAL UX ENHANCEMENTS ====================

/**
 * Show loading spinner on button during async operations
 */
function showLoadingState(button) {
    if (!button) return;

    const originalText = button.innerHTML;
    const originalDisabled = button.disabled;

    button.disabled = true;
    button.classList.add("loading");
    button.innerHTML = '<i class="fa-solid fa-spinner"></i> Loading...';

    return {
        restore: function () {
            button.disabled = originalDisabled;
            button.classList.remove("loading");
            button.innerHTML = originalText;
        },
    };
}

/**
 * Show success feedback on button
 */
function showSuccessState(button, duration = 2000) {
    if (!button) return;

    const originalText = button.innerHTML;
    button.classList.add("success");
    button.innerHTML = '<i class="fa-solid fa-check"></i> Success!';

    setTimeout(() => {
        button.classList.remove("success");
        button.innerHTML = originalText;
    }, duration);
}

/**
 * Show error feedback on button
 */
function showErrorState(button, message = "Error", duration = 2000) {
    if (!button) return;

    const originalText = button.innerHTML;
    button.classList.add("error");
    button.innerHTML = `<i class="fa-solid fa-exclamation-circle"></i> ${message}`;

    setTimeout(() => {
        button.classList.remove("error");
        button.innerHTML = originalText;
    }, duration);
}

/**
 * Enhance form submissions with loading state
 */
function enhanceFormSubmit(formId, onSubmit) {
    const form = document.getElementById(formId);
    if (!form) return;

    form.addEventListener("submit", async (e) => {
        e.preventDefault();

        const submitBtn = form.querySelector('button[type="submit"]');
        const loadingState = showLoadingState(submitBtn);

        try {
            await onSubmit(e);
            if (loadingState) loadingState.restore();
        } catch (err) {
            console.error("Form submission error:", err);
            showErrorState(submitBtn, "Error");
            if (loadingState) loadingState.restore();
        }
    });
}

/**
 * Add smooth scroll behavior
 */
function smoothScroll(target, duration = 300) {
    const element = document.querySelector(target);
    if (!element) return;

    element.scrollIntoView({
        behavior: "smooth",
        block: "start",
    });
}

/**
 * Add animation to elements on scroll
 */
function observeAnimations() {
    const observer = new IntersectionObserver(
        (entries) => {
            entries.forEach((entry) => {
                if (entry.isIntersecting) {
                    entry.target.classList.add("animate");
                    observer.unobserve(entry.target);
                }
            });
        },
        {
            threshold: 0.1,
        },
    );

    document.querySelectorAll("[data-animate]").forEach((el) => {
        observer.observe(el);
    });
}

/**
 * Toast notification system
 */
function showToast(message, type = "info", duration = 3000) {
    const toastContainer =
        document.getElementById("toast-container") || createToastContainer();

    const toast = document.createElement("div");
    toast.className = `toast toast-${type}`;
    toast.innerHTML = `
        <i class="fa-solid fa-${getToastIcon(type)}"></i>
        <span>${message}</span>
        <button class="toast-close" onclick="this.parentElement.remove()">×</button>
    `;

    toastContainer.appendChild(toast);

    // Animate in
    setTimeout(() => toast.classList.add("show"), 10);

    // Auto remove
    setTimeout(() => {
        toast.classList.remove("show");
        setTimeout(() => toast.remove(), 300);
    }, duration);
}

function createToastContainer() {
    const container = document.createElement("div");
    container.id = "toast-container";
    container.style.cssText = `
        position: fixed;
        top: 20px;
        right: 20px;
        z-index: 9999;
        display: flex;
        flex-direction: column;
        gap: 10px;
    `;
    document.body.appendChild(container);
    return container;
}

function getToastIcon(type) {
    const icons = {
        success: "check-circle",
        error: "exclamation-circle",
        warning: "triangle-exclamation",
        info: "circle-info",
    };
    return icons[type] || "circle-info";
}

/**
 * Add tooltip functionality
 */
function initTooltips() {
    document.querySelectorAll("[data-tooltip]").forEach((el) => {
        el.addEventListener("mouseenter", (e) => {
            const tooltip = document.createElement("div");
            tooltip.className = "tooltip";
            tooltip.textContent = el.dataset.tooltip;
            tooltip.style.cssText = `
                position: absolute;
                background: #102a43;
                color: white;
                padding: 8px 12px;
                border-radius: 6px;
                font-size: 12px;
                white-space: nowrap;
                z-index: 1000;
                pointer-events: none;
                animation: fadeIn 0.3s ease;
            `;
            document.body.appendChild(tooltip);

            const rect = el.getBoundingClientRect();
            tooltip.style.left =
                rect.left + rect.width / 2 - tooltip.offsetWidth / 2 + "px";
            tooltip.style.top = rect.top - tooltip.offsetHeight - 8 + "px";

            el.addEventListener("mouseleave", () => tooltip.remove(), {
                once: true,
            });
        });
    });
}

/**
 * Debounce function for input handlers
 */
function debounce(func, wait) {
    let timeout;
    return function executedFunction(...args) {
        const later = () => {
            clearTimeout(timeout);
            func(...args);
        };
        clearTimeout(timeout);
        timeout = setTimeout(later, wait);
    };
}

/**
 * Throttle function for scroll/resize handlers
 */
function throttle(func, limit) {
    let inThrottle;
    return function (...args) {
        if (!inThrottle) {
            func.apply(this, args);
            inThrottle = true;
            setTimeout(() => (inThrottle = false), limit);
        }
    };
}

/**
 * Initialize page animations on load
 */
document.addEventListener("DOMContentLoaded", () => {
    // Add animations.css if not already present
    if (!document.querySelector('link[href*="animations.css"]')) {
        const link = document.createElement("link");
        link.rel = "stylesheet";
        link.href = "/css/animations.css";
        document.head.appendChild(link);
    }

    observeAnimations();
    initTooltips();

    // Add smooth transitions to all links
    document.querySelectorAll('a:not([target="_blank"])').forEach((link) => {
        link.addEventListener("click", function (e) {
            if (!this.href.includes("#")) {
                e.currentTarget.classList.add("page-transition");
            }
        });
    });
});

// Export for use in other scripts
window.UX = {
    showLoadingState,
    showSuccessState,
    showErrorState,
    enhanceFormSubmit,
    smoothScroll,
    observeAnimations,
    showToast,
    initTooltips,
    debounce,
    throttle,
};
