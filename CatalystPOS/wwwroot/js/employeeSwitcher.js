window.employeeSwitcher = {
    setupClickHandlers: (dotNetRef) => {
        document.addEventListener('click', function(e) {
            const employeeOption = e.target.closest('[data-employee-id]');
            if (employeeOption) {
                const employeeId = parseInt(employeeOption.getAttribute('data-employee-id'));
                dotNetRef.invokeMethodAsync('SelectEmployeeFromJs', employeeId);
                e.preventDefault();
                e.stopPropagation();
            }
        });
    }
};

