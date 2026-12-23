import assert from 'node:assert/strict';
import test from 'node:test';
import { useTable } from '@tanstack/react-table';
import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { dataTableOptions } from '../src/components/data-table-options.ts';

test('clinic tables sort order numbers and reset pagination when search narrows the results', async () => {
    let table;
    function TableFixture() {
        table = useTable({
            ...dataTableOptions,
            data: [
                { number: 'ORD-10', name: 'Sample' },
                { number: 'ORD-2', name: 'Only Match' },
                { number: 'ORD-3', name: 'Sample' },
            ],
            columns: [{ accessorKey: 'number' }, { accessorKey: 'name' }],
            initialState: { pagination: { pageSize: 2 } },
        });
        return null;
    }
    renderToStaticMarkup(createElement(TableFixture));
    const visibleNumbers = () => table.getRowModel().rows.map((row) => row.original.number);

    table.getColumn('number').toggleSorting(false);
    assert.deepEqual(visibleNumbers(), ['ORD-2', 'ORD-3']);
    await Promise.resolve();

    table.nextPage();
    assert.deepEqual(visibleNumbers(), ['ORD-10']);

    table.setGlobalFilter('only match');
    // Computing the filtered rows schedules the page reset.
    table.getRowModel();
    await Promise.resolve();
    assert.deepEqual(visibleNumbers(), ['ORD-2']);
    assert.equal(table.getCanPreviousPage(), false);
});
