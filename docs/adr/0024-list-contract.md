---
status: accepted
date: 2026-12-17
decision-makers: Ankit Kumar Roy
---

# Page lists with limit and offset

## Context and Problem Statement

`GET /api/invoices` is the first list endpoint, and the customer list comes next. A list needs paging, filters and a stable order. Once a client uses it, changing the contract breaks that client.

What does a list request and response look like?

## Considered Options

* Offset paging with `limit` and `offset`
* Keyset paging with a cursor

## Decision Outcome

Chosen option: "Offset paging", because the list screen needs page numbers and a total, and at this size the skipped rows cost little.

* `limit` defaults to 25 and must be 1 to 100. `offset` defaults to 0 and can't be negative. Anything else returns 400.
* Filters are `status` and `customerId`. An unknown status returns 400.
* The order is fixed: newest first, by `Id` descending. Ids are unique, so every request sorts the same way.
* The response is an object with `items`, `totalCount` and `nextLink`. `nextLink` keeps the filters and is `null` on the last page. The endpoint builds it from the `Page` that the query returns.
* Items are summaries without lines. `GET /api/invoices/{id}` still returns the full invoice.

### Consequences

* Good, because new filters, a `sort` parameter or new fields can be added without breaking clients.
* Bad, because deep pages get slower, as the database still reads the skipped rows.
* Bad, because an invoice created while someone is paging pushes the rest down, so one row can show up twice.

## Pros and Cons of the Options

### Keyset paging with a cursor

* Good, because it stays fast on deep pages and new rows don't shift it.
* Bad, because it can't jump to a page or give a total easily, and the list screen needs both.

## More Information

* https://learn.microsoft.com/azure/architecture/best-practices/api-design#implement-data-pagination-and-filtering
* https://learn.microsoft.com/azure/architecture/best-practices/api-implementation#handling-large-requests-and-responses
* https://learn.microsoft.com/ef/core/querying/pagination
