class SidebarManager {
    constructor() {
        this.sidebar = document.getElementById('sidebar');
        this.mainContent = document.getElementById('mainContent');
        this.sidebarToggle = document.getElementById('sidebarToggle');
        this.mobileToggle = document.getElementById('mobileToggle');
        this.sidebarOverlay = document.getElementById('sidebarOverlay');
        this.isCollapsed = false;
        this.isMobile = window.innerWidth <= 768;

        this.init();
    }

    init() {
        this.bindEvents();
        this.handleResize();
        this.initSubmenu();
        this.setActiveLink();

        const savedState = localStorage.getItem('sidebarCollapsed');
        if (savedState === 'true' && !this.isMobile) {
            this.collapse();
        }
    }

    bindEvents() {

        if (this.sidebarToggle) {
            this.sidebarToggle.addEventListener('click', () => {
                if (this.isMobile) {
                    this.toggleMobile();
                } else {
                    this.toggle();
                }
            });
        }


        if (this.mobileToggle) {
            this.mobileToggle.addEventListener('click', () => {
                this.toggleMobile();
            });
        }

        if (this.sidebarOverlay) {
            this.sidebarOverlay.addEventListener('click', () => {
                this.closeMobile();
            });
        }

         window.addEventListener('resize', () => {
            this.handleResize();
        });

        document.addEventListener('click', (e) => {
            if (!e.target.closest('.has-submenu')) {
                this.closeAllSubmenus();
            }
        });
    }

    toggle() {
        if (this.isCollapsed) {
            this.expand();
        } else {
            this.collapse();
        }
    }

    collapse() {
        this.sidebar.classList.add('collapsed');
        this.mainContent.classList.add('expanded');
        this.isCollapsed = true;
        this.closeAllSubmenus();

        localStorage.setItem('sidebarCollapsed', 'true');
    }

    expand() {
        this.sidebar.classList.remove('collapsed');
        this.mainContent.classList.remove('expanded');
        this.isCollapsed = false;

        localStorage.setItem('sidebarCollapsed', 'false');
    }

    toggleMobile() {
        this.sidebar.classList.toggle('show');
        this.sidebarOverlay.classList.toggle('show');
        document.body.style.overflow = this.sidebar.classList.contains('show') ? 'hidden' : '';
    }

    closeMobile() {
        this.sidebar.classList.remove('show');
        this.sidebarOverlay.classList.remove('show');
        document.body.style.overflow = '';
    }

    handleResize() {
        const wasMobile = this.isMobile;
        this.isMobile = window.innerWidth <= 768;

        if (wasMobile !== this.isMobile) {
            if (this.isMobile) {

                this.closeMobile();
                this.expand(); 
            } else {
                this.closeMobile();
                const savedState = localStorage.getItem('sidebarCollapsed');
                if (savedState === 'true') {
                    this.collapse();
                }
            }
        }
    }

    initSubmenu() {
        const submenuToggles = document.querySelectorAll('.submenu-toggle');

        submenuToggles.forEach(toggle => {
            toggle.addEventListener('click', (e) => {
                e.preventDefault();

                if (this.isCollapsed && !this.isMobile) {
                    return; 
                }

                const parentItem = toggle.closest('.has-submenu');
                const submenu = parentItem.querySelector('.submenu');

                this.toggleSubmenu(parentItem, submenu);
            });
        });
    }

    toggleSubmenu(parentItem, submenu) {
        const isOpen = parentItem.classList.contains('open');

        this.closeAllSubmenus();

        if (!isOpen) {
            parentItem.classList.add('open');
            submenu.classList.add('show');
        }
    }

    closeAllSubmenus() {
        const openSubmenus = document.querySelectorAll('.has-submenu.open');
        openSubmenus.forEach(item => {
            item.classList.remove('open');
            const submenu = item.querySelector('.submenu');
            if (submenu) {
                submenu.classList.remove('show');
            }
        });
    }

    setActiveLink() {

        const currentPath = window.location.pathname;
        const navLinks = document.querySelectorAll('.sidebar-nav .nav-link');

        navLinks.forEach(link => {
            link.classList.remove('active');

            const href = link.getAttribute('asp-page') || link.getAttribute('href');
            if (href && (currentPath.includes(href) || (href === '/Index' && currentPath === '/'))) {
                link.classList.add('active');

                const parentSubmenu = link.closest('.has-submenu');
                if (parentSubmenu) {
                    const submenu = parentSubmenu.querySelector('.submenu');
                    parentSubmenu.classList.add('open');
                    submenu.classList.add('show');
                }
            }
        });
    }

    addNotificationBadge(linkSelector, count) {
        const link = document.querySelector(linkSelector);
        if (link && count > 0) {
            const badge = document.createElement('span');
            badge.className = 'nav-badge';
            badge.textContent = count > 99 ? '99+' : count;
            link.style.position = 'relative';
            link.appendChild(badge);
        }
    }


    removeNotificationBadge(linkSelector) {
        const link = document.querySelector(linkSelector);
        if (link) {
            const badge = link.querySelector('.nav-badge');
            if (badge) {
                badge.remove();
            }
        }
    }
}

document.addEventListener('DOMContentLoaded', () => {
    const sidebarManager = new SidebarManager();

    window.sidebarManager = sidebarManager;

    const logoutBtn = document.getElementById('logoutBtn');
    const logoutModal = document.getElementById('logoutModal');
    const cancelLogoutBtn = document.getElementById('cancelLogout');
    const confirmLogoutBtn = document.getElementById('confirmLogout');
    const logoutForm = document.getElementById('logoutForm');


    if (logoutBtn && logoutModal) {
        logoutBtn.addEventListener('click', () => {
            logoutModal.classList.remove('hidden');
            logoutModal.style.display = 'flex'; 
            document.body.style.overflow = 'hidden';
        });
    }

    if (cancelLogoutBtn && logoutModal) {
        cancelLogoutBtn.addEventListener('click', () => {
            logoutModal.classList.add('hidden');
        });
    }

    if (confirmLogoutBtn && logoutForm) {
        confirmLogoutBtn.addEventListener('click', () => {
            logoutForm.submit();
        });
    }
    if (logoutModal) {
        logoutModal.addEventListener('click', (event) => {
            if (event.target === logoutModal) {
                logoutModal.classList.add('hidden');
            }
        });
    }
});

document.addEventListener('click', (e) => {
    const navLink = e.target.closest('.nav-link:not(.submenu-toggle)');
    if (navLink && navLink.getAttribute('asp-page')) {
        navLink.classList.add('loading');

        setTimeout(() => {
            navLink.classList.remove('loading');
        }, 1000);
    }
});

document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape' && window.innerWidth <= 768) {
        const sidebar = document.getElementById('sidebar');
        if (sidebar.classList.contains('show')) {
            window.sidebarManager.closeMobile();
        }
    }

    if (e.ctrlKey && e.key === 'b' && window.innerWidth > 768) {
        e.preventDefault();
        window.sidebarManager.toggle();
    }
});

document.addEventListener('click', (e) => {
    const link = e.target.closest('a[href^="#"]');
    if (link) {
        e.preventDefault();
        const target = document.querySelector(link.getAttribute('href'));
        if (target) {
            target.scrollIntoView({
                behavior: 'smooth',
                block: 'start'
            });
        }
    }
});

document.querySelectorAll('.nav-link').forEach(link => {
    link.addEventListener('mouseenter', function () {
        if (!this.classList.contains('active')) {
            this.style.transform = 'translateX(4px)';
        }
    });

    link.addEventListener('mouseleave', function () {
        this.style.transform = 'translateX(0)';
    });

});