// Keep drag feedback in the browser and send the group to the editor on drop.
export function attach(list, receiver) {
	let draggedRows = [];
	let marker;

	function clearMarker() {
		marker?.classList.remove('drop-before', 'drop-after');
		marker = undefined;
	}

	function endDrag() {
		clearMarker();
		for (const row of draggedRows) row.classList.remove('dragging');
		draggedRows = [];
	}

	function isAfter(event, row) {
		const bounds = row.getBoundingClientRect();
		return event.clientY >= bounds.top + bounds.height / 2;
	}

	list.addEventListener('dragstart', event => {
		const handle = event.target.closest('[draggable="true"]');
		if (!handle) return;
		const source = handle.closest('[data-mod-id]');
		draggedRows = source.dataset.selected === 'true'
			? Array.from(list.querySelectorAll('[data-selected="true"]'))
			: [source];
		event.dataTransfer.effectAllowed = 'move';
		event.dataTransfer.setData('text/plain', source.dataset.modId);
		event.dataTransfer.setDragImage(source, event.clientX - source.getBoundingClientRect().left, 16);
		for (const row of draggedRows) row.classList.add('dragging');
	});

	list.addEventListener('dragover', event => {
		if (!draggedRows.length) return;
		event.preventDefault();
		clearMarker();
		const target = event.target.closest('[data-mod-id]');
		const canDrop = target && !draggedRows.includes(target);
		event.dataTransfer.dropEffect = canDrop ? 'move' : 'none';
		if (canDrop) {
			marker = target;
			marker.classList.add(isAfter(event, target) ? 'drop-after' : 'drop-before');
		}
	});

	list.addEventListener('dragleave', event => {
		if (!list.contains(event.relatedTarget)) clearMarker();
	});

	list.addEventListener('drop', event => {
		if (!draggedRows.length) return;
		event.preventDefault();
		const target = event.target.closest('[data-mod-id]');
		if (target && !draggedRows.includes(target)) {
			const ids = draggedRows.map(row => row.dataset.modId);
			receiver.invokeMethodAsync('DropMods', ids, target.dataset.modId, isAfter(event, target))
				.catch(error => { if (list.isConnected) console.error(error); });
		}
		endDrag();
	});

	list.addEventListener('dragend', endDrag);
}
