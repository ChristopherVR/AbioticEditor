// Keep drag feedback in the browser and send a single move to the editor on drop.
export function attach(list, receiver) {
	let source;
	let marker;

	function clearMarker() {
		marker?.classList.remove('drop-before', 'drop-after');
		marker = undefined;
	}

	function endDrag() {
		clearMarker();
		source?.classList.remove('dragging');
		source = undefined;
	}

	function isAfter(event, row) {
		const bounds = row.getBoundingClientRect();
		return event.clientY >= bounds.top + bounds.height / 2;
	}

	list.addEventListener('dragstart', event => {
		const handle = event.target.closest('[draggable="true"]');
		if (!handle) return;
		source = handle.closest('[data-mod-id]');
		event.dataTransfer.effectAllowed = 'move';
		event.dataTransfer.setData('text/plain', source.dataset.modId);
		event.dataTransfer.setDragImage(source, event.clientX - source.getBoundingClientRect().left, 16);
		source.classList.add('dragging');
	});

	list.addEventListener('dragover', event => {
		if (!source) return;
		event.preventDefault();
		event.dataTransfer.dropEffect = 'move';
		clearMarker();
		const target = event.target.closest('[data-mod-id]');
		if (target && target !== source) {
			marker = target;
			marker.classList.add(isAfter(event, target) ? 'drop-after' : 'drop-before');
		}
	});

	list.addEventListener('dragleave', event => {
		if (!list.contains(event.relatedTarget)) clearMarker();
	});

	list.addEventListener('drop', event => {
		if (!source) return;
		event.preventDefault();
		const target = event.target.closest('[data-mod-id]');
		if (target && target !== source) {
			receiver.invokeMethodAsync('DropMod', source.dataset.modId, target.dataset.modId, isAfter(event, target))
				.catch(error => { if (list.isConnected) console.error(error); });
		}
		endDrag();
	});

	list.addEventListener('dragend', endDrag);
}
