import { useState } from "react";

type Card = { id: string; title: string; labels: string[]; assignees: string[]; dueDate?: string };
type List = { id: string; title: string; cards: Card[] };

const seed: List[] = [
  { id: "l1", title: "Backlog", cards: [{ id: "c1", title: "Audit current IA", labels: ["research"], assignees: ["Sam"] }] },
  { id: "l2", title: "In Progress", cards: [{ id: "c2", title: "Build design system tokens", labels: ["frontend"], assignees: ["Maya"], dueDate: "Aug 12" }] },
  { id: "l3", title: "Done", cards: [] }
];

export default function App() {
  const [lists, setLists] = useState(seed);
  const [dragged, setDragged] = useState<{ cardId: string; listId: string } | null>(null);

  function drop(toListId: string) {
    if (!dragged) return;
    setLists((current) => {
      const card = current.find((list) => list.id === dragged.listId)?.cards.find((item) => item.id === dragged.cardId);
      if (!card) return current;
      return current.map((list) => {
        if (list.id === dragged.listId) return { ...list, cards: list.cards.filter((item) => item.id !== card.id) };
        if (list.id === toListId) return { ...list, cards: [...list.cards, card] };
        return list;
      });
    });
    setDragged(null);
  }

  return (
    <main className="shell">
      <header><h1>Website Relaunch</h1><button>Invite</button></header>
      <section className="lists">
        {lists.map((list) => (
          <div className="list" key={list.id} onDragOver={(event) => event.preventDefault()} onDrop={() => drop(list.id)}>
            <h2>{list.title}</h2>
            {list.cards.map((card) => (
              <article className="card" key={card.id} draggable onDragStart={() => setDragged({ cardId: card.id, listId: list.id })}>
                <strong>{card.title}</strong>
                <span>{card.labels.join(", ")}</span>
                <small>{card.assignees.join(", ")}</small>
              </article>
            ))}
          </div>
        ))}
      </section>
    </main>
  );
}
