import { render, screen } from '@testing-library/react';
import { expect, it } from 'vitest';
import { PageTitle } from '../modules/admin/shared';
import { pageTitles } from '../layouts/pageTitles';
import { navigationGroups, doctorNavigation, cashierNavigation } from '../layouts/navigation';
it.each(Object.keys(pageTitles))('renders one contextual heading and decorative icon for %s',page=>{
 const {container}=render(<PageTitle page={page}><button>Accion</button></PageTitle>);
 expect(screen.getAllByRole('heading',{level:1})).toHaveLength(1);
 expect(screen.getByRole('heading',{name:pageTitles[page].title})).toBeTruthy();
 expect(screen.getByText(pageTitles[page].description)).toBeTruthy();
 expect(container.querySelector('.dashboard-page-title-icon')?.getAttribute('aria-hidden')).toBe('true');
 expect(screen.getByRole('button',{name:'Accion'})).toBeTruthy();
});
it('covers every existing dashboard navigation destination',()=>{
 const items=[...navigationGroups.flatMap(g=>g.items),...doctorNavigation.items,...cashierNavigation.items];
 for(const item of items)expect(pageTitles[item.route]).toBeDefined();
});
