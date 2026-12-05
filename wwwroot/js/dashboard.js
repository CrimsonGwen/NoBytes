document.querySelectorAll('.dash-nav-item').forEach(btn => {
    btn.addEventListener('click', () => {
        document.querySelectorAll('.dash-nav-item').forEach(b => b.classList.remove('is-active'));
        document.querySelectorAll('.dash-panel').forEach(p => p.classList.remove('is-visible'));

        btn.classList.add('is-active');
        const targetId = btn.getAttribute('data-target');
        const targetPanel = document.getElementById(targetId);

        if (targetPanel) {
          targetPanel.classList.add('is-visible');
        }
   });
});