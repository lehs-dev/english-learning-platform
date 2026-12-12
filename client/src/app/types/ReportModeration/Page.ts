import type { Item } from './Item';

export type Page = {
  items: Item[];
  total: number;
  page: number;
  pageSize: number;
};
