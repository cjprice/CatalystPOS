window.dragDropHelper = {
    preventDefault: function (e) {
        e.preventDefault();
        e.stopPropagation();
        return false;
    },
    
    getClosestSwimlane: function (element) {
        while (element && !element.classList.contains('swimlane')) {
            element = element.parentElement;
        }
        return element;
    },
    
    getColumnId: function (element) {
        const swimlane = this.getClosestSwimlane(element);
        if (swimlane) {
            return swimlane.getAttribute('data-column-id') || swimlane.getAttribute('data-column-status');
        }
        return null;
    }
};

