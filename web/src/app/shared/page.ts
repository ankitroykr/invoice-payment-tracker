/** One page of a list, as the API returns it. */
export interface Page<T> {
  items: T[];
  /** How many items match across all pages. */
  totalCount: number;
  /** The address of the next page, or null on the last page. */
  nextLink: string | null;
}
