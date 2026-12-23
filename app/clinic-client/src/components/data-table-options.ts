import {
    columnFilteringFeature,
    createFilteredRowModel,
    createPaginatedRowModel,
    createSortedRowModel,
    filterFn_includesString,
    globalFilteringFeature,
    rowPaginationFeature,
    rowSortingFeature,
    sortFn_alphanumeric,
    sortFn_datetime,
    sortFn_text,
    tableFeatures,
} from '@tanstack/react-table';

export const dataTableOptions = {
    features: tableFeatures({
        columnFilteringFeature,
        globalFilteringFeature,
        rowPaginationFeature,
        rowSortingFeature,
        filteredRowModel: createFilteredRowModel(),
        paginatedRowModel: createPaginatedRowModel(),
        sortedRowModel: createSortedRowModel(),
        filterFns: { includesString: filterFn_includesString },
        sortFns: {
            alphanumeric: sortFn_alphanumeric,
            datetime: sortFn_datetime,
            text: sortFn_text,
        },
    }),
    globalFilterFn: 'includesString',
} as const;
